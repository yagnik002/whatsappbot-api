namespace WhatsAppBot.API.Services;

public interface IStoreService
{
    Task<StoreDto> GetStoreAsync(Guid storeId);
    Task<StoreDto> UpdateStoreAsync(Guid storeId, UpdateStoreRequest request);
    Task<bool> EnableWhatsAppBotAsync(Guid storeId, string whatsAppPhoneNumber);
    Task<bool> DisableWhatsAppBotAsync(Guid storeId);
    Task<IEnumerable<StoreUserDto>> GetStoreUsersAsync(Guid storeId);
    Task<StoreUserDto> AddStoreUserAsync(Guid storeId, AddStoreUserRequest request);
    Task<bool> RemoveStoreUserAsync(Guid storeId, Guid userId);
}

public class StoreDto
{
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
    public bool IsBotEnabled { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class UpdateStoreRequest
{
    public string? StoreName { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
}

public class StoreUserDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class AddStoreUserRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
