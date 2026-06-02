using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WhatsAppBot.API.Models;

public class StoreUser
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid? StoreId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? WhatsAppPhoneNumber { get; set; }

    [BsonRepresentation(BsonType.String)]
    public UserRole Role { get; set; } = UserRole.Employee;

    [BsonRepresentation(BsonType.String)]
    public UserType UserType { get; set; } = UserType.StoreUser;

    public bool IsActive { get; set; } = true;
    public bool IsEmailVerified { get; set; } = false;
    public bool IsPhoneVerified { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    [BsonIgnore]
    public Store? Store { get; set; }
}

public enum UserRole
{
    Owner,
    Manager,
    Employee,
    Cashier,
    Supervisor
}

public enum UserType
{
    StoreUser,
    SystemOwner
}
