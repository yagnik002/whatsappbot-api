using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WhatsAppBot.API.Models;

public class Product
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid StoreId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }

    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal? DiscountPrice { get; set; }

    public int Quantity { get; set; }
    public int MinimumStock { get; set; }
    public int MaximumStock { get; set; }

    public string Category { get; set; } = string.Empty;
    public string? Unit { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    [BsonIgnore]
    public Store? Store { get; set; }
    [BsonIgnore]
    public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
    [BsonIgnore]
    public ICollection<StockHistory> StockHistories { get; set; } = new List<StockHistory>();
}
