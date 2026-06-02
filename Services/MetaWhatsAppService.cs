using MongoDB.Driver;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WhatsAppBot.API.Data;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Services;

/// <summary>
/// WhatsApp service backed by Meta Cloud API (replaces Twilio).
///
/// Meta Cloud API docs: https://developers.facebook.com/docs/whatsapp/cloud-api
///
/// Config keys required (appsettings.json → MetaSettings):
///   PhoneNumberId   – the numeric phone-number ID from Meta Business → WhatsApp → API Setup
///   AccessToken     – permanent System User token (or temporary test token)
///   VerifyToken     – any secret string you set in the Meta webhook configuration
/// </summary>
public class MetaWhatsAppService : IWhatsAppService
{
    private readonly IConfiguration       _configuration;
    private readonly ILogger<MetaWhatsAppService> _logger;
    private readonly MongoDbContext        _context;
    private readonly IOpenAiNlpService     _nlp;
    private readonly HttpClient            _http;

    private readonly string _phoneNumberId;
    private readonly string _accessToken;
    private const   string  GraphApiBase = "https://graph.facebook.com/v19.0";

    public MetaWhatsAppService(
        IConfiguration configuration,
        ILogger<MetaWhatsAppService> logger,
        MongoDbContext context,
        IOpenAiNlpService nlp,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _logger        = logger;
        _context       = context;
        _nlp           = nlp;
        _http          = httpClientFactory.CreateClient("MetaGraph");

        var meta = _configuration.GetSection("MetaSettings");
        _phoneNumberId = meta["PhoneNumberId"] ?? throw new InvalidOperationException("MetaSettings:PhoneNumberId missing");
        _accessToken   = meta["AccessToken"]   ?? throw new InvalidOperationException("MetaSettings:AccessToken missing");
    }

    // ── Send plain text ───────────────────────────────────────────────────────

    public async Task<bool> SendMessageAsync(string toPhoneNumber, string message)
    {
        try
        {
            var to = NormaliseNumber(toPhoneNumber);
            var payload = new
            {
                messaging_product = "whatsapp",
                to,
                type = "text",
                text = new { body = message }
            };
            return await PostToMetaAsync(payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Meta WA message to {To}", toPhoneNumber);
            return false;
        }
    }

    // ── Send invoice ──────────────────────────────────────────────────────────

    public async Task<bool> SendInvoiceAsync(string toPhoneNumber, Guid invoiceId)
    {
        try
        {
            var invoice = await _context.Invoices.Find(i => i.Id == invoiceId).FirstOrDefaultAsync();
            if (invoice == null) return false;

            var store    = await _context.Stores.Find(s => s.Id == invoice.StoreId).FirstOrDefaultAsync();
            var customer = invoice.CustomerId.HasValue
                ? await _context.Customers.Find(c => c.Id == invoice.CustomerId.Value).FirstOrDefaultAsync()
                : null;

            var text = FormatInvoiceMessage(invoice, store?.StoreName ?? "Your Store", customer?.Name ?? "Customer");
            return await SendMessageAsync(toPhoneNumber, text);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send invoice {Id}", invoiceId);
            return false;
        }
    }

    // ── Handle incoming webhook (Meta POST body) ──────────────────────────────

    public async Task<bool> HandleWebhookAsync(string messageBody, string fromPhoneNumber)
    {
        try
        {
            _logger.LogInformation("Meta WA from {From}: {Body}", fromPhoneNumber, messageBody);

            var rawFrom = NormaliseNumber(fromPhoneNumber);

            // Is sender a registered store owner?
            var store = await _context.Stores
                .Find(s => s.WhatsAppPhoneNumber != null
                        && s.IsBotEnabled
                        && NormaliseNumber(s.WhatsAppPhoneNumber) == rawFrom)
                .FirstOrDefaultAsync();

            if (store != null)
                await HandleStoreOwnerMessageAsync(messageBody, fromPhoneNumber, store);
            else
                await HandleCustomerMessageAsync(messageBody, fromPhoneNumber);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Webhook handling error");
            return false;
        }
    }

    // ── Low-stock alert ───────────────────────────────────────────────────────

    public async Task<bool> SendStockAlertAsync(Guid storeId, Guid productId)
    {
        try
        {
            var store   = await _context.Stores.Find(s => s.Id == storeId).FirstOrDefaultAsync();
            var product = await _context.Products.Find(p => p.Id == productId).FirstOrDefaultAsync();
            if (store == null || product == null || string.IsNullOrEmpty(store.WhatsAppPhoneNumber))
                return false;

            var msg = $"⚠️ *Low Stock Alert — {store.StoreName}*\n\n" +
                      $"Product: *{product.Name}*\n" +
                      $"SKU: {product.SKU}\n" +
                      $"Current Stock: *{product.Quantity}*\n" +
                      $"Minimum Stock: {product.MinimumStock}\n\n" +
                      $"Please restock soon.";

            return await SendMessageAsync(store.WhatsAppPhoneNumber, msg);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stock alert failed for product {Id}", productId);
            return false;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private: store-owner NLP handler
    // ─────────────────────────────────────────────────────────────────────────

    private async Task HandleStoreOwnerMessageAsync(string body, string from, Store store)
    {
        var intent = await _nlp.ParseMessageAsync(body);

        switch (intent.Action)
        {
            case "add_stock":
            case "remove_stock":
                await HandleStockUpdateAsync(from, store, intent);
                break;

            case "check_stock":
                await HandleStockCheckAsync(from, store, intent);
                break;

            case "today_sales":
                await HandleTodaySalesAsync(from, store);
                break;

            case "add_product":
                await SendMessageAsync(from,
                    "➕ To add a new product, please use the Customer Admin panel or reply:\n" +
                    "*add product <name> price <price> sku <sku>*\n\n" +
                    "Or visit your admin dashboard.");
                break;

            default:
                var hint = string.IsNullOrEmpty(intent.ReplyHint) ? "" : $"\n\n_{intent.ReplyHint}_";
                await SendMessageAsync(from,
                    $"🤖 *{store.StoreName} Bot*\n\n" +
                    $"I understand these commands:\n" +
                    $"• *add 50 pepsi* — add stock\n" +
                    $"• *remove 10 cola* — reduce stock\n" +
                    $"• *check pepsi* — view stock level\n" +
                    $"• *today sales* — today's summary\n" +
                    $"• *low stock* — items below minimum" +
                    hint);
                break;
        }
    }

    private async Task HandleStockUpdateAsync(string from, Store store, ParsedIntent intent)
    {
        if (string.IsNullOrEmpty(intent.ProductName) || intent.Quantity == null)
        {
            await SendMessageAsync(from,
                "❓ I couldn't understand the product or quantity.\n" +
                "Try: *add 50 pepsi* or *remove 10 cola bottles*");
            return;
        }

        // Fuzzy match product by name (case-insensitive contains)
        var allProducts = await _context.Products
            .Find(p => p.StoreId == store.Id && p.IsActive)
            .ToListAsync();

        var product = allProducts.FirstOrDefault(p =>
            p.Name.Contains(intent.ProductName, StringComparison.OrdinalIgnoreCase));

        if (product == null)
        {
            await SendMessageAsync(from,
                $"❌ Product *{intent.ProductName}* not found in *{store.StoreName}*.\n" +
                $"Please check the product name or add it via admin panel.");
            return;
        }

        var delta    = intent.Action == "add_stock" ? intent.Quantity.Value : -intent.Quantity.Value;
        var previous = product.Quantity;
        product.Quantity += delta;

        if (product.Quantity < 0)
        {
            await SendMessageAsync(from,
                $"⚠️ Cannot remove *{intent.Quantity}* units — only *{previous}* in stock.");
            return;
        }

        var history = new StockHistory
        {
            Id               = Guid.NewGuid(),
            ProductId        = product.Id,
            StoreId          = store.Id,
            PreviousQuantity = previous,
            NewQuantity      = product.Quantity,
            QuantityChanged  = delta,
            TransactionType  = delta > 0 ? StockTransactionType.Purchase : StockTransactionType.Sale,
            Reason           = $"WhatsApp bot: {intent.Raw}"
        };

        await _context.Products.ReplaceOneAsync(p => p.Id == product.Id, product);
        await _context.StockHistories.InsertOneAsync(history);

        var verb    = intent.Action == "add_stock" ? "added to" : "removed from";
        var unitStr = string.IsNullOrEmpty(intent.Unit) ? "units" : intent.Unit;

        var reply = $"✅ *{intent.Quantity} {unitStr} of {product.Name}* {verb} stock successfully!\n\n" +
                    $"📦 *{store.StoreName} — {product.Name}*\n" +
                    $"Previous: {previous}\n" +
                    $"Change:   {(delta > 0 ? "+" : "")}{delta}\n" +
                    $"Current:  *{product.Quantity}*";

        if (product.Quantity <= product.MinimumStock)
            reply += $"\n\n⚠️ Stock is below minimum ({product.MinimumStock}). Consider restocking!";

        await SendMessageAsync(from, reply);
    }

    private async Task HandleStockCheckAsync(string from, Store store, ParsedIntent intent)
    {
        if (string.IsNullOrEmpty(intent.ProductName))
        {
            // No specific product — show all low stock
            var low = await _context.Products
                .Find(p => p.StoreId == store.Id && p.IsActive && p.Quantity <= p.MinimumStock)
                .ToListAsync();

            if (!low.Any())
            {
                await SendMessageAsync(from, "✅ All products are above minimum stock levels.");
                return;
            }

            var lines = low.Select(p => $"• {p.Name}: *{p.Quantity}* (min {p.MinimumStock})");
            await SendMessageAsync(from,
                $"⚠️ *Low Stock — {store.StoreName}*\n\n" + string.Join("\n", lines));
            return;
        }

        var allProducts = await _context.Products
            .Find(p => p.StoreId == store.Id && p.IsActive)
            .ToListAsync();

        var product = allProducts.FirstOrDefault(p =>
            p.Name.Contains(intent.ProductName, StringComparison.OrdinalIgnoreCase));

        if (product == null)
        {
            await SendMessageAsync(from,
                $"❌ Product *{intent.ProductName}* not found in *{store.StoreName}*.");
            return;
        }

        var status = product.Quantity <= product.MinimumStock ? "⚠️ LOW" : "✅ OK";
        await SendMessageAsync(from,
            $"📦 *{product.Name}*\n" +
            $"Current Stock: *{product.Quantity}*\n" +
            $"Min Stock: {product.MinimumStock}\n" +
            $"Status: {status}");
    }

    private async Task HandleTodaySalesAsync(string from, Store store)
    {
        var today    = DateTime.UtcNow.Date;
        var invoices = await _context.Invoices
            .Find(i => i.StoreId == store.Id && i.CreatedAt >= today)
            .ToListAsync();

        var total = invoices.Sum(i => i.TotalAmount);
        var paid  = invoices.Sum(i => i.PaidAmount);

        await SendMessageAsync(from,
            $"📊 *Today's Sales — {store.StoreName}*\n\n" +
            $"Invoices:    {invoices.Count}\n" +
            $"Total Billed:    ₹{total:N2}\n" +
            $"Collected:   ₹{paid:N2}\n" +
            $"Outstanding: ₹{total - paid:N2}");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private: customer handler
    // ─────────────────────────────────────────────────────────────────────────

    private async Task HandleCustomerMessageAsync(string body, string from)
    {
        var rawFrom  = NormaliseNumber(from);
        var customer = await _context.Customers
            .Find(c => c.WhatsAppPhoneNumber != null && NormaliseNumber(c.WhatsAppPhoneNumber!) == rawFrom)
            .FirstOrDefaultAsync();

        if (customer == null)
        {
            await SendMessageAsync(from,
                "👋 Hi! I'm a WhatsApp shop bot.\n" +
                "Please ask your shopkeeper to register your number.");
            return;
        }

        var intent = await _nlp.ParseMessageAsync(body);

        switch (intent.Action)
        {
            case "invoice_request":
            {
                var invoice = await _context.Invoices
                    .Find(i => i.CustomerId == customer.Id && i.PaymentStatus != PaymentStatus.Paid)
                    .SortByDescending(i => i.CreatedAt)
                    .FirstOrDefaultAsync();

                if (invoice == null)
                {
                    await SendMessageAsync(from, "✅ You have no outstanding invoices. All paid up!");
                    return;
                }

                var store = await _context.Stores.Find(s => s.Id == invoice.StoreId).FirstOrDefaultAsync();
                await SendMessageAsync(from,
                    FormatInvoiceMessage(invoice, store?.StoreName ?? "Shop", customer.Name));
                break;
            }

            case "balance_check":
            {
                var msg = $"💳 *Your Balance — {customer.Name}*\n\n" +
                          $"Current Due: ₹{customer.CurrentBalance:N2}" +
                          (customer.CreditLimit.HasValue ? $"\nCredit Limit: ₹{customer.CreditLimit:N2}" : "");
                await SendMessageAsync(from, msg);
                break;
            }

            default:
                await SendMessageAsync(from,
                    $"👋 Hi {customer.Name}! I can help with:\n\n" +
                    $"• *invoice* — view your latest unpaid bill\n" +
                    $"• *balance* — check your account balance");
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private: HTTP + formatting helpers
    // ─────────────────────────────────────────────────────────────────────────

    private async Task<bool> PostToMetaAsync(object payload)
    {
        var url     = $"{GraphApiBase}/{_phoneNumberId}/messages";
        var json    = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        var response = await _http.PostAsync(url, content);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            _logger.LogError("Meta API error {Status}: {Body}", response.StatusCode, body);
        }

        return response.IsSuccessStatusCode;
    }

    private static string NormaliseNumber(string number) =>
        number.Replace("whatsapp:", "", StringComparison.OrdinalIgnoreCase)
              .Replace("+", "").Replace(" ", "").Replace("-", "").Trim();

    private static string FormatInvoiceMessage(Invoice invoice, string storeName, string customerName)
    {
        var lines = invoice.InvoiceItems.Select(item =>
            $"  • {item.ProductName} x{item.Quantity} @ ₹{item.UnitPrice:N2} = ₹{item.Total:N2}");

        return
            $"🧾 *Invoice — {storeName}*\n" +
            $"────────────────────\n" +
            $"Invoice #: {invoice.InvoiceNumber}\n" +
            $"Date: {invoice.InvoiceDate:dd MMM yyyy}\n" +
            $"Customer: {customerName}\n\n" +
            $"*Items:*\n" + string.Join("\n", lines) + "\n\n" +
            $"Sub Total:  ₹{invoice.SubTotal:N2}\n" +
            (invoice.TaxAmount > 0      ? $"Tax ({invoice.TaxPercentage}%): ₹{invoice.TaxAmount:N2}\n"  : "") +
            (invoice.DiscountAmount > 0 ? $"Discount: -₹{invoice.DiscountAmount:N2}\n"                  : "") +
            $"────────────────────\n" +
            $"*Total:  ₹{invoice.TotalAmount:N2}*\n" +
            (invoice.PaidAmount > 0
                ? $"Paid:    ₹{invoice.PaidAmount:N2}\n" +
                  $"Due:     ₹{invoice.TotalAmount - invoice.PaidAmount:N2}\n" : "") +
            $"\nStatus: {invoice.PaymentStatus}" +
            (invoice.Notes != null ? $"\nNote: {invoice.Notes}" : "");
    }
}
