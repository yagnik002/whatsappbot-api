using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WhatsAppBot.API.Models;

public class Store
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    public string StoreName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;

    public string? WhatsAppPhoneNumber { get; set; }
    public bool IsBotEnabled { get; set; } = false;
    public string? TwilioPhoneNumberSid { get; set; }

    [BsonRepresentation(BsonType.String)]
    public StoreStatus Status { get; set; } = StoreStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; } = true;

    [BsonIgnore]
    public ICollection<StoreUser> StoreUsers { get; set; } = new List<StoreUser>();
    [BsonIgnore]
    public ICollection<Product> Products { get; set; } = new List<Product>();
    [BsonIgnore]
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    [BsonIgnore]
    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
    [BsonIgnore]
    public ICollection<StoreTransaction> Transactions { get; set; } = new List<StoreTransaction>();
}

public enum StoreStatus
{
    Pending,
    Active,
    Suspended,
    Inactive
}
