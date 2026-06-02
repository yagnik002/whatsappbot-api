using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WhatsAppBot.API.Models;

public class StockHistory
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid ProductId { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid StoreId { get; set; }

    public int PreviousQuantity { get; set; }
    public int NewQuantity { get; set; }
    public int QuantityChanged { get; set; }

    [BsonRepresentation(BsonType.String)]
    public StockTransactionType TransactionType { get; set; }

    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonIgnore]
    public Product? Product { get; set; }
}

public enum StockTransactionType
{
    Purchase,
    Sale,
    Adjustment,
    Damage,
    Return,
    Transfer
}
