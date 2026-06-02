using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WhatsAppBot.API.Models;

public class StoreTransaction
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid StoreId { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid? InvoiceId { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid? UserId { get; set; }

    public decimal Amount { get; set; }

    [BsonRepresentation(BsonType.String)]
    public TransactionType TransactionType { get; set; }

    [BsonRepresentation(BsonType.String)]
    public PaymentMethod PaymentMethod { get; set; }

    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }

    [BsonRepresentation(BsonType.String)]
    public TransactionStatus Status { get; set; } = TransactionStatus.Completed;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonIgnore]
    public Store? Store { get; set; }
}

public enum TransactionType
{
    Sale,
    Payment,
    Refund,
    Adjustment,
    Expense
}

public enum PaymentMethod
{
    Cash,
    CreditCard,
    DebitCard,
    MobilePayment,
    Check,
    BankTransfer,
    Other
}

public enum TransactionStatus
{
    Pending,
    Completed,
    Failed,
    Cancelled
}
