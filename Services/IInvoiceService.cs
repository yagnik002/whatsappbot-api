using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Services;

public interface IInvoiceService
{
    Task<InvoiceDto> GetInvoiceAsync(Guid storeId, Guid invoiceId);
    Task<IEnumerable<InvoiceDto>> GetStoreInvoicesAsync(Guid storeId, InvoiceStatus? status = null);
    Task<InvoiceDto> CreateInvoiceAsync(Guid storeId, CreateInvoiceRequest request);
    Task<InvoiceDto> UpdateInvoiceAsync(Guid storeId, Guid invoiceId, UpdateInvoiceRequest request);
    Task<bool> SendInvoiceViaWhatsAppAsync(Guid storeId, Guid invoiceId);
    Task<bool> MarkAsPaidAsync(Guid storeId, Guid invoiceId, decimal paidAmount);
}

public class InvoiceDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public string? CustomerName { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public List<InvoiceItemDto> Items { get; set; } = new();
}

public class InvoiceItemDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
}

public class CreateInvoiceRequest
{
    public Guid? CustomerId { get; set; }
    public List<InvoiceItemRequest> Items { get; set; } = new();
    public decimal TaxPercentage { get; set; } = 0;
    public decimal DiscountAmount { get; set; } = 0;
    public string? Notes { get; set; }
}

public class InvoiceItemRequest
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; } = 0;
}

public class UpdateInvoiceRequest
{
    public decimal? TaxPercentage { get; set; }
    public decimal? DiscountAmount { get; set; }
    public string? Notes { get; set; }
}
