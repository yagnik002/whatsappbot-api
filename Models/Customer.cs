using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WhatsAppBot.API.Models;

public class Customer
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid StoreId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? WhatsAppPhoneNumber { get; set; }

    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }

    public string? Notes { get; set; }
    public decimal? CreditLimit { get; set; }
    public decimal CurrentBalance { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastPurchaseDate { get; set; }

    [BsonIgnore]
    public Store? Store { get; set; }
    [BsonIgnore]
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}
