using MongoDB.Driver;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;
using WhatsAppBot.API.Data;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Services;

// ─── Interface ───────────────────────────────────────────────────────────────

public interface IWhatsAppService
{
    Task<bool> SendMessageAsync(string toPhoneNumber, string message);
    Task<bool> SendInvoiceAsync(string toPhoneNumber, Guid invoiceId);
    Task<bool> HandleWebhookAsync(string messageBody, string fromPhoneNumber);
    Task<bool> SendStockAlertAsync(Guid storeId, Guid productId);
}

// ─── Implementation ──────────────────────────────────────────────────────────

public class WhatsAppService : IWhatsAppService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<WhatsAppService> _logger;
    private readonly MongoDbContext _context;

    private readonly string _fromNumber; // e.g. "whatsapp:+14155238886"

    public WhatsAppService(
        IConfiguration configuration,
        ILogger<WhatsAppService> logger,
        MongoDbContext context)
    {
        _configuration = configuration;
        _logger        = logger;
        _context       = context;

        var twilioSection = _configuration.GetSection("TwilioSettings");
        var accountSid    = twilioSection["AccountSid"]  ?? throw new InvalidOperationException("TwilioSettings:AccountSid is missing");
        var authToken     = twilioSection["AuthToken"]   ?? throw new InvalidOperationException("TwilioSettings:AuthToken is missing");
        _fromNumber       = twilioSection["PhoneNumber"] ?? throw new InvalidOperationException("TwilioSettings:PhoneNumber is missing");

        TwilioClient.Init(accountSid, authToken);
    }

    // ── Send a plain text message ─────────────────────────────────────────────

    public async Task<bool> SendMessageAsync(string toPhoneNumber, string message)
    {
        try
        {
            var to = NormaliseWhatsAppNumber(toPhoneNumber);

            var msg = await MessageResource.CreateAsync(
                body: message,
                from: new PhoneNumber(_fromNumber),
                to:   new PhoneNumber(to)
            );

            _logger.LogInformation("WA message sent to {To}. SID: {Sid}", to, msg.Sid);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send WA message to {To}", toPhoneNumber);
            return false;
        }
    }

    // ── Format + send an invoice ──────────────────────────────────────────────

    public async Task<bool> SendInvoiceAsync(string toPhoneNumber, Guid invoiceId)
    {
        try
        {
            var invoice = await _context.Invoices
                .Find(i => i.Id == invoiceId)
                .FirstOrDefaultAsync();

            if (invoice == null)
            {
                _logger.LogWarning("Invoice {Id} not found", invoiceId);
                return false;
            }

            var store = await _context.Stores
                .Find(s => s.Id == invoice.StoreId)
                .FirstOrDefaultAsync();

            var storeName    = store?.StoreName ?? "Your Store";
            var customerName = "Customer";

            if (invoice.CustomerId.HasValue)
            {
                var customer = await _context.Customers
                    .Find(c => c.Id == invoice.CustomerId.Value)
                    .FirstOrDefaultAsync();
                if (customer != null)
                    customerName = customer.Name;
            }

            var message = FormatInvoiceMessage(invoice, storeName, customerName);
            return await SendMessageAsync(toPhoneNumber, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send invoice {Id}", invoiceId);
            return false;
        }
    }

    // ── Handle incoming webhook message ──────────────────────────────────────

    public async Task<bool> HandleWebhookAsync(string messageBody, string fromPhoneNumber)
    {
        try
        {
            _logger.LogInformation("Incoming WA from {From}: {Body}", fromPhoneNumber, messageBody);

            var body = messageBody.Trim().ToLowerInvariant();

            // Find store whose WhatsApp number matches the sender (store owner texting their own bot)
            var store = await _context.Stores
                .Find(s => s.WhatsAppPhoneNumber != null
                        && s.IsBotEnabled
                        && s.WhatsAppPhoneNumber == NormaliseRawNumber(fromPhoneNumber))
                .FirstOrDefaultAsync();

            if (store != null)
                await HandleStoreOwnerMessageAsync(body, fromPhoneNumber, store);
            else
                await HandleCustomerMessageAsync(body, fromPhoneNumber);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling webhook");
            return false;
        }
    }

    // ── Low-stock alert ───────────────────────────────────────────────────────

    public async Task<bool> SendStockAlertAsync(Guid storeId, Guid productId)
    {
        try
        {
            var store = await _context.Stores
                .Find(s => s.Id == storeId)
                .FirstOrDefaultAsync();

            if (store == null || string.IsNullOrEmpty(store.WhatsAppPhoneNumber))
                return false;

            var product = await _context.Products
                .Find(p => p.Id == productId)
                .FirstOrDefaultAsync();

            if (product == null)
                return false;

            var message =
                $"⚠️ *Low Stock Alert — {store.StoreName}*\n\n" +
                $"Product: *{product.Name}*\n" +
                $"SKU: {product.SKU}\n" +
                $"Current Stock: *{product.Quantity}*\n" +
                $"Minimum Stock: {product.MinimumStock}\n\n" +
                $"Please restock soon.";

            return await SendMessageAsync(store.WhatsAppPhoneNumber, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send stock alert for product {Id}", productId);
            return false;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private: bot handlers
    // ─────────────────────────────────────────────────────────────────────────

    private async Task HandleCustomerMessageAsync(string body, string fromPhoneNumber)
    {
        // Try to find this sender as a registered customer
        var rawFrom = NormaliseRawNumber(fromPhoneNumber);
        var customer = await _context.Customers
            .Find(c => c.WhatsAppPhoneNumber != null
                    && NormaliseRawNumber(c.WhatsAppPhoneNumber!) == rawFrom)
            .FirstOrDefaultAsync();

        if (customer == null)
        {
            await SendMessageAsync(fromPhoneNumber,
                "👋 Hi! I'm a WhatsApp shop bot.\n" +
                "Please ask your shopkeeper to register your number as a customer.");
            return;
        }

        if (body.StartsWith("invoice") || body.StartsWith("bill"))
        {
            var invoice = await _context.Invoices
                .Find(i => i.CustomerId == customer.Id && i.PaymentStatus != PaymentStatus.Paid)
                .SortByDescending(i => i.CreatedAt)
                .FirstOrDefaultAsync();

            if (invoice == null)
            {
                await SendMessageAsync(fromPhoneNumber, "✅ You have no outstanding invoices. All paid up!");
                return;
            }

            var store = await _context.Stores.Find(s => s.Id == invoice.StoreId).FirstOrDefaultAsync();
            await SendMessageAsync(fromPhoneNumber,
                FormatInvoiceMessage(invoice, store?.StoreName ?? "Shop", customer.Name));
        }
        else if (body.StartsWith("balance") || body.StartsWith("due"))
        {
            var msg = $"💳 *Your Balance — {customer.Name}*\n\n" +
                      $"Current Due: ₹{customer.CurrentBalance:N2}" +
                      (customer.CreditLimit.HasValue
                          ? $"\nCredit Limit: ₹{customer.CreditLimit:N2}" : "");
            await SendMessageAsync(fromPhoneNumber, msg);
        }
        else
        {
            await SendMessageAsync(fromPhoneNumber,
                $"👋 Hi {customer.Name}! I can help you with:\n\n" +
                $"• *invoice* — view your latest unpaid bill\n" +
                $"• *balance* — check your account balance");
        }
    }

    private async Task HandleStoreOwnerMessageAsync(string body, string fromPhoneNumber, Store store)
    {
        if (body.StartsWith("stock"))
        {
            var lowStock = await _context.Products
                .Find(p => p.StoreId == store.Id && p.Quantity <= p.MinimumStock && p.IsActive)
                .ToListAsync();

            if (!lowStock.Any())
            {
                await SendMessageAsync(fromPhoneNumber, "✅ All products are above minimum stock levels.");
                return;
            }

            var lines = lowStock.Select(p =>
                $"• {p.Name} (SKU: {p.SKU}): {p.Quantity} left (min: {p.MinimumStock})");

            await SendMessageAsync(fromPhoneNumber,
                $"⚠️ *Low Stock — {store.StoreName}*\n\n" + string.Join("\n", lines));
        }
        else if (body.StartsWith("sales") || body.StartsWith("today"))
        {
            var today    = DateTime.UtcNow.Date;
            var invoices = await _context.Invoices
                .Find(i => i.StoreId == store.Id && i.CreatedAt >= today)
                .ToListAsync();

            var total = invoices.Sum(i => i.TotalAmount);
            var paid  = invoices.Sum(i => i.PaidAmount);

            await SendMessageAsync(fromPhoneNumber,
                $"📊 *Today's Sales — {store.StoreName}*\n\n" +
                $"Invoices: {invoices.Count}\n" +
                $"Total Billed: ₹{total:N2}\n" +
                $"Total Collected: ₹{paid:N2}");
        }
        else
        {
            await SendMessageAsync(fromPhoneNumber,
                $"🤖 *{store.StoreName} Bot*\n\n" +
                $"Commands:\n" +
                $"• *stock* — view low-stock items\n" +
                $"• *sales* — today's sales summary");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private: formatting helpers
    // ─────────────────────────────────────────────────────────────────────────

    private static string FormatInvoiceMessage(Invoice invoice, string storeName, string customerName)
    {
        var lines = invoice.InvoiceItems.Select(item =>
            $"  • {item.ProductName} x{item.Quantity} @ ₹{item.UnitPrice:N2} = ₹{item.Total:N2}");

        return
            $"🧾 *Invoice from {storeName}*\n" +
            $"────────────────────\n" +
            $"Invoice #: {invoice.InvoiceNumber}\n" +
            $"Date: {invoice.InvoiceDate:dd MMM yyyy}\n" +
            $"Customer: {customerName}\n\n" +
            $"*Items:*\n" + string.Join("\n", lines) + "\n\n" +
            $"Sub Total:  ₹{invoice.SubTotal:N2}\n" +
            (invoice.TaxAmount > 0    ? $"Tax ({invoice.TaxPercentage}%): ₹{invoice.TaxAmount:N2}\n"  : "") +
            (invoice.DiscountAmount > 0 ? $"Discount: -₹{invoice.DiscountAmount:N2}\n" : "") +
            $"────────────────────\n" +
            $"*Total:  ₹{invoice.TotalAmount:N2}*\n" +
            (invoice.PaidAmount > 0
                ? $"Paid:    ₹{invoice.PaidAmount:N2}\n" +
                  $"Due:     ₹{invoice.TotalAmount - invoice.PaidAmount:N2}\n"
                : "") +
            $"\nStatus: {invoice.PaymentStatus}" +
            (invoice.Notes != null ? $"\nNote: {invoice.Notes}" : "");
    }

    /// <summary>Ensures number has "whatsapp:+{digits}" format for Twilio.</summary>
    private static string NormaliseWhatsAppNumber(string number)
    {
        if (number.StartsWith("whatsapp:", StringComparison.OrdinalIgnoreCase))
            return number;

        var digits = number.TrimStart('+').Replace(" ", "").Replace("-", "");
        return $"whatsapp:+{digits}";
    }

    /// <summary>Strips "whatsapp:" prefix + spaces for comparison.</summary>
    private static string NormaliseRawNumber(string number) =>
        number.Replace("whatsapp:", "", StringComparison.OrdinalIgnoreCase)
              .Replace(" ", "").Replace("-", "");
}
