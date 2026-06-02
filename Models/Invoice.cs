using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WhatsAppBot.API.Models;

public class Invoice
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid StoreId { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid? CustomerId { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public DateTime InvoiceDate { get; set; }
    public DateTime? DueDate { get; set; }

    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TaxPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; }

    [BsonRepresentation(BsonType.String)]
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    [BsonRepresentation(BsonType.String)]
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    public string? Notes { get; set; }
    public bool IsSentToWhatsApp { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Embedded subdocuments — stored inside the invoice document
    public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();

    [BsonIgnore]
    public Store? Store { get; set; }
    [BsonIgnore]
    public Customer? Customer { get; set; }
}

public class InvoiceItem
{
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid InvoiceId { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }

    [BsonIgnore]
    public Invoice? Invoice { get; set; }
    [BsonIgnore]
    public Product? Product { get; set; }
}

public enum InvoiceStatus
{
    Draft,
    Sent,
    Viewed,
    Paid,
    Cancelled
}

public enum PaymentStatus
{
    Pending,
    PartiallyPaid,
    Paid,
    Overdue,
    Cancelled
}
