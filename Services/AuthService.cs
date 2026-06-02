using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Bson;
using MongoDB.Driver;
using WhatsAppBot.API.Data;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Services;

public class AuthService : IAuthService
{
    private readonly MongoDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;
    private readonly IWhatsAppService _whatsApp;

    public AuthService(
        MongoDbContext context,
        IConfiguration configuration,
        ILogger<AuthService> logger,
        IWhatsAppService whatsApp)
    {
        _context       = context;
        _configuration = configuration;
        _logger        = logger;
        _whatsApp      = whatsApp;
    }

    // ===== CUSTOMER AUTHENTICATION =====

    public async Task<AuthResponse> RegisterStoreAsync(StoreRegistrationRequest request)
    {
        try
        {
            var emailFilter = Builders<Store>.Filter.Regex(
                s => s.Email,
                new BsonRegularExpression($"^{request.Email}$", "i"));

            var existingStore = await _context.Stores.Find(emailFilter).FirstOrDefaultAsync();
            if (existingStore != null)
                return new AuthResponse { Success = false, Message = "Email already registered" };

            // Normalise WA number: use provided WA number, else fall back to phone number
            var waNumber = !string.IsNullOrWhiteSpace(request.WhatsAppPhoneNumber)
                ? request.WhatsAppPhoneNumber.Trim()
                : request.PhoneNumber.Trim();

            var store = new Store
            {
                Id = Guid.NewGuid(),
                StoreName = request.StoreName,
                OwnerName = request.OwnerName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                Address = request.Address,
                City = request.City,
                State = request.State,
                PostalCode = request.PostalCode,
                Country = request.Country,
                WhatsAppPhoneNumber = waNumber,
                IsBotEnabled = true,
                Status = StoreStatus.Active,   // auto-activate on registration
                IsActive = true
            };

            var owner = new StoreUser
            {
                Id = Guid.NewGuid(),
                StoreId = store.Id,
                Name = request.OwnerName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = UserRole.Owner,
                UserType = UserType.StoreUser,  // Customer/Store owner user type
                IsActive = true
            };

            await _context.Stores.InsertOneAsync(store);
            await _context.StoreUsers.InsertOneAsync(owner);

            _logger.LogInformation("New store registered: {StoreName} ({StoreId})", store.StoreName, store.Id);

            // Send a welcome WhatsApp message to the store owner
            _ = Task.Run(async () =>
            {
                try
                {
                    await _whatsApp.SendMessageAsync(waNumber,
                        $"👋 Welcome to *WA Business*, {request.OwnerName}!\n\n" +
                        $"Your store *{request.StoreName}* is now live and your WhatsApp bot is active. 🎉\n\n" +
                        $"Your customers can now message this number to:\n" +
                        $"• *invoice* — get their latest bill\n" +
                        $"• *balance* — check their account balance\n\n" +
                        $"You can message here too:\n" +
                        $"• *stock* — see low-stock items\n" +
                        $"• *sales* — today's sales summary\n\n" +
                        $"Login to your admin panel to add products and customers. 🚀");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Welcome WA message failed for {WaNumber}", waNumber);
                }
            });

            return new AuthResponse
            {
                Success = true,
                Message = "Store registered successfully",
                User = new UserDto
                {
                    Id = owner.Id,
                    StoreId = store.Id,
                    Name = owner.Name,
                    Email = owner.Email,
                    PhoneNumber = owner.PhoneNumber,
                    Role = owner.Role.ToString()
                },
                AccessToken = GenerateAccessToken(owner, store),
                RefreshToken = GenerateRefreshToken()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error registering store: {Message}", ex.Message);
            return new AuthResponse { Success = false, Message = "An error occurred during registration" };
        }
    }

    public async Task<AuthResponse> CustomerLoginAsync(LoginRequest request)
    {
        try
        {
            var emailFilter = Builders<StoreUser>.Filter.And(
                Builders<StoreUser>.Filter.Regex(
                    u => u.Email,
                    new BsonRegularExpression($"^{request.Email}$", "i")),
                Builders<StoreUser>.Filter.Eq(u => u.UserType, UserType.StoreUser)
            );

            var user = await _context.StoreUsers.Find(emailFilter).FirstOrDefaultAsync();

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return new AuthResponse { Success = false, Message = "Invalid email or password" };

            if (!user.IsActive)
                return new AuthResponse { Success = false, Message = "User account is inactive" };

            var store = await _context.Stores.Find(s => s.Id == user.StoreId).FirstOrDefaultAsync();

            user.LastLoginAt = DateTime.UtcNow;
            await _context.StoreUsers.ReplaceOneAsync(u => u.Id == user.Id, user);

            _logger.LogInformation("Customer user logged in: {Email}", user.Email);

            return new AuthResponse
            {
                Success = true,
                Message = "Login successful",
                User = new UserDto
                {
                    Id = user.Id,
                    StoreId = user.StoreId,
                    Name = user.Name,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    Role = user.Role.ToString(),
                    StoreName = store?.StoreName
                },
                AccessToken = GenerateAccessToken(user, store!),
                RefreshToken = GenerateRefreshToken()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error during customer login: {Message}", ex.Message);
            return new AuthResponse { Success = false, Message = "An error occurred during login" };
        }
    }

    // ===== OWNER AUTHENTICATION (config-based, no DB) =====

    public AuthResponse SystemOwnerRegisterAsync(OwnerRegisterRequest request)
    {
        var ownerSettings = _configuration.GetSection("OwnerSettings");
        var validKey = ownerSettings.GetValue<string>("RegisterKey");

        if (request.RegisterKey != validKey)
            return new AuthResponse { Success = false, Message = "Invalid register key" };

        var name = ownerSettings.GetValue<string>("Name")!;
        var email = ownerSettings.GetValue<string>("Email")!;

        _logger.LogInformation("System owner registered (config-based): {Email}", email);

        return new AuthResponse
        {
            Success = true,
            Message = "Owner authenticated successfully",
            User = new UserDto
            {
                Id = Guid.Empty,
                Name = name,
                Email = email,
                Role = "SuperAdmin"
            },
            AccessToken = GenerateOwnerAccessToken(name, email),
            RefreshToken = GenerateRefreshToken()
        };
    }

    public AuthResponse SystemOwnerLoginAsync(LoginRequest request)
    {
        var ownerSettings = _configuration.GetSection("OwnerSettings");
        var configEmail = ownerSettings.GetValue<string>("Email");
        var configPassword = ownerSettings.GetValue<string>("Password");
        var name = ownerSettings.GetValue<string>("Name")!;

        if (!string.Equals(request.Email, configEmail, StringComparison.OrdinalIgnoreCase)
            || request.Password != configPassword)
            return new AuthResponse { Success = false, Message = "Invalid email or password" };

        _logger.LogInformation("System owner logged in: {Email}", configEmail);

        return new AuthResponse
        {
            Success = true,
            Message = "Owner login successful",
            User = new UserDto
            {
                Id = Guid.Empty,
                Name = name,
                Email = configEmail!,
                Role = "SuperAdmin"
            },
            AccessToken = GenerateOwnerAccessToken(name, configEmail!),
            RefreshToken = GenerateRefreshToken()
        };
    }

    private string GenerateAccessToken(StoreUser user, Store? store)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings.GetValue<string>("Secret")!));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new("userType", user.UserType.ToString()),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        // Add StoreId only if it's a StoreUser (not SystemOwner)
        if (user.StoreId.HasValue && user.StoreId != Guid.Empty)
        {
            claims.Add(new Claim("storeId", user.StoreId.ToString()!));
        }

        var token = new JwtSecurityToken(
            issuer: jwtSettings.GetValue<string>("Issuer"),
            audience: jwtSettings.GetValue<string>("Audience"),
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(jwtSettings.GetValue<int>("ExpirationMinutes")),
            signingCredentials: new SigningCredentials(secretKey, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string GenerateOwnerAccessToken(string name, string email)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings.GetValue<string>("Secret")!));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "owner"),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Name, name),
            new("userType", "SystemOwner"),
            new(ClaimTypes.Role, "SuperAdmin")
        };

        var token = new JwtSecurityToken(
            issuer: jwtSettings.GetValue<string>("Issuer"),
            audience: jwtSettings.GetValue<string>("Audience"),
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(jwtSettings.GetValue<int>("ExpirationMinutes")),
            signingCredentials: new SigningCredentials(secretKey, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken() =>
        Convert.ToBase64String(new byte[32]);
}
