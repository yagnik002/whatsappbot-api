using MongoDB.Driver;
using WhatsAppBot.API.Data;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Services;

public class InvoiceService : IInvoiceService
{
    private readonly MongoDbContext _context;
    private readonly ILogger<InvoiceService> _logger;
    private readonly IWhatsAppService _whatsAppService;

    public InvoiceService(
        MongoDbContext context,
        ILogger<InvoiceService> logger,
        IWhatsAppService whatsAppService)
    {
        _context = context;
        _logger = logger;
        _whatsAppService = whatsAppService;
    }

    public async Task<InvoiceDto> GetInvoiceAsync(Guid storeId, Guid invoiceId)
    {
        var invoice = await _context.Invoices
            .Find(i => i.Id == invoiceId && i.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (invoice == null)
            throw new InvalidOperationException("Invoice not found");

        return MapToDto(invoice);
    }

    public async Task<IEnumerable<InvoiceDto>> GetStoreInvoicesAsync(Guid storeId, InvoiceStatus? status = null)
    {
        var filter = Builders<Invoice>.Filter.Eq(i => i.StoreId, storeId);
        if (status.HasValue)
            filter &= Builders<Invoice>.Filter.Eq(i => i.Status, status.Value);

        var invoices = await _context.Invoices.Find(filter).ToListAsync();
        return invoices.Select(MapToDto);
    }

    public async Task<InvoiceDto> CreateInvoiceAsync(Guid storeId, CreateInvoiceRequest request)
    {
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            StoreId = storeId,
            CustomerId = request.CustomerId,
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}",
            InvoiceDate = DateTime.UtcNow,
            TaxPercentage = request.TaxPercentage,
            DiscountAmount = request.DiscountAmount,
            Notes = request.Notes,
            Status = InvoiceStatus.Draft
        };

        decimal subTotal = 0;
        foreach (var item in request.Items)
        {
            var product = await _context.Products
                .Find(p => p.Id == item.ProductId && p.StoreId == storeId)
                .FirstOrDefaultAsync();

            if (product == null)
                throw new InvalidOperationException($"Product {item.ProductId} not found");

            var itemTotal = (item.Quantity * item.UnitPrice) - item.Discount;
            subTotal += itemTotal;

            invoice.InvoiceItems.Add(new InvoiceItem
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoice.Id,
                ProductId = item.ProductId,
                ProductName = product.Name,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Discount = item.Discount,
                Total = itemTotal
            });
        }

        invoice.SubTotal = subTotal;
        invoice.TaxAmount = subTotal * (request.TaxPercentage / 100);
        invoice.TotalAmount = subTotal + invoice.TaxAmount - request.DiscountAmount;

        await _context.Invoices.InsertOneAsync(invoice);

        _logger.LogInformation("Invoice created: {InvoiceNumber} in store {StoreId}", invoice.InvoiceNumber, storeId);
        return MapToDto(invoice);
    }

    public async Task<InvoiceDto> UpdateInvoiceAsync(Guid storeId, Guid invoiceId, UpdateInvoiceRequest request)
    {
        var invoice = await _context.Invoices
            .Find(i => i.Id == invoiceId && i.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (invoice == null)
            throw new InvalidOperationException("Invoice not found");

        if (request.TaxPercentage.HasValue) invoice.TaxPercentage = request.TaxPercentage.Value;
        if (request.DiscountAmount.HasValue) invoice.DiscountAmount = request.DiscountAmount.Value;
        if (!string.IsNullOrEmpty(request.Notes)) invoice.Notes = request.Notes;

        invoice.TaxAmount = invoice.SubTotal * (invoice.TaxPercentage / 100);
        invoice.TotalAmount = invoice.SubTotal + invoice.TaxAmount - invoice.DiscountAmount;
        invoice.UpdatedAt = DateTime.UtcNow;

        await _context.Invoices.ReplaceOneAsync(i => i.Id == invoiceId, invoice);
        return MapToDto(invoice);
    }

    public async Task<bool> SendInvoiceViaWhatsAppAsync(Guid storeId, Guid invoiceId)
    {
        var invoice = await _context.Invoices
            .Find(i => i.Id == invoiceId && i.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (invoice == null || !invoice.CustomerId.HasValue)
            return false;

        var customer = await _context.Customers
            .Find(c => c.Id == invoice.CustomerId.Value)
            .FirstOrDefaultAsync();

        if (customer == null || string.IsNullOrEmpty(customer.WhatsAppPhoneNumber))
            return false;

        var result = await _whatsAppService.SendInvoiceAsync(customer.WhatsAppPhoneNumber, invoiceId);
        if (result)
        {
            invoice.IsSentToWhatsApp = true;
            invoice.Status = InvoiceStatus.Sent;
            await _context.Invoices.ReplaceOneAsync(i => i.Id == invoiceId, invoice);
        }

        return result;
    }

    public async Task<bool> MarkAsPaidAsync(Guid storeId, Guid invoiceId, decimal paidAmount)
    {
        var invoice = await _context.Invoices
            .Find(i => i.Id == invoiceId && i.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (invoice == null)
            return false;

        invoice.PaidAmount = paidAmount;
        invoice.PaymentStatus = paidAmount >= invoice.TotalAmount
            ? PaymentStatus.Paid
            : PaymentStatus.PartiallyPaid;
        invoice.Status = paidAmount >= invoice.TotalAmount ? InvoiceStatus.Paid : InvoiceStatus.Sent;
        invoice.UpdatedAt = DateTime.UtcNow;

        await _context.Invoices.ReplaceOneAsync(i => i.Id == invoiceId, invoice);
        return true;
    }

    private static InvoiceDto MapToDto(Invoice invoice) => new()
    {
        Id = invoice.Id,
        InvoiceNumber = invoice.InvoiceNumber,
        InvoiceDate = invoice.InvoiceDate,
        SubTotal = invoice.SubTotal,
        TaxAmount = invoice.TaxAmount,
        TotalAmount = invoice.TotalAmount,
        PaidAmount = invoice.PaidAmount,
        Status = invoice.Status.ToString(),
        PaymentStatus = invoice.PaymentStatus.ToString(),
        Items = invoice.InvoiceItems.Select(ii => new InvoiceItemDto
        {
            ProductId = ii.ProductId,
            ProductName = ii.ProductName,
            Quantity = ii.Quantity,
            UnitPrice = ii.UnitPrice,
            Total = ii.Total
        }).ToList()
    };
}
