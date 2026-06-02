namespace WhatsAppBot.API.Services;

public interface IAuthService
{
    // Customer authentication
    Task<AuthResponse> RegisterStoreAsync(StoreRegistrationRequest request);
    Task<AuthResponse> CustomerLoginAsync(LoginRequest request);

    // Owner authentication (config-based, no DB)
    AuthResponse SystemOwnerRegisterAsync(OwnerRegisterRequest request);
    AuthResponse SystemOwnerLoginAsync(LoginRequest request);
}

public class StoreRegistrationRequest
{
    public string StoreName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? WhatsAppPhoneNumber { get; set; }   // owner's WA number for the bot
    public string Password { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class OtpLoginRequest
{
    public string PhoneNumber { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
}

public class OwnerRegisterRequest
{
    public string RegisterKey { get; set; } = string.Empty;
}

public class AuthResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public UserDto? User { get; set; }
}

public class UserDto
{
    public Guid Id { get; set; }
    public Guid? StoreId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? StoreName { get; set; }
}
