using MongoDB.Bson;
using MongoDB.Driver;
using WhatsAppBot.API.Data;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Services;

public class StoreService : IStoreService
{
    private readonly MongoDbContext _context;
    private readonly ILogger<StoreService> _logger;

    public StoreService(MongoDbContext context, ILogger<StoreService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<StoreDto> GetStoreAsync(Guid storeId)
    {
        var store = await _context.Stores.Find(s => s.Id == storeId).FirstOrDefaultAsync();
        if (store == null)
            throw new InvalidOperationException("Store not found");

        return MapToDto(store);
    }

    public async Task<StoreDto> UpdateStoreAsync(Guid storeId, UpdateStoreRequest request)
    {
        var store = await _context.Stores.Find(s => s.Id == storeId).FirstOrDefaultAsync();
        if (store == null)
            throw new InvalidOperationException("Store not found");

        if (!string.IsNullOrEmpty(request.StoreName)) store.StoreName = request.StoreName;
        if (!string.IsNullOrEmpty(request.Address)) store.Address = request.Address;
        if (!string.IsNullOrEmpty(request.City)) store.City = request.City;
        if (!string.IsNullOrEmpty(request.State)) store.State = request.State;
        if (!string.IsNullOrEmpty(request.PostalCode)) store.PostalCode = request.PostalCode;

        store.UpdatedAt = DateTime.UtcNow;
        await _context.Stores.ReplaceOneAsync(s => s.Id == storeId, store);

        _logger.LogInformation("Store {StoreId} updated", storeId);
        return MapToDto(store);
    }

    public async Task<bool> EnableWhatsAppBotAsync(Guid storeId, string whatsAppPhoneNumber)
    {
        var store = await _context.Stores.Find(s => s.Id == storeId).FirstOrDefaultAsync();
        if (store == null)
            return false;

        store.WhatsAppPhoneNumber = whatsAppPhoneNumber;
        store.IsBotEnabled = true;
        store.UpdatedAt = DateTime.UtcNow;

        await _context.Stores.ReplaceOneAsync(s => s.Id == storeId, store);

        _logger.LogInformation("WhatsApp bot enabled for store {StoreId}", storeId);
        return true;
    }

    public async Task<bool> DisableWhatsAppBotAsync(Guid storeId)
    {
        var store = await _context.Stores.Find(s => s.Id == storeId).FirstOrDefaultAsync();
        if (store == null)
            return false;

        store.IsBotEnabled = false;
        store.UpdatedAt = DateTime.UtcNow;

        await _context.Stores.ReplaceOneAsync(s => s.Id == storeId, store);

        _logger.LogInformation("WhatsApp bot disabled for store {StoreId}", storeId);
        return true;
    }

    public async Task<IEnumerable<StoreUserDto>> GetStoreUsersAsync(Guid storeId)
    {
        var users = await _context.StoreUsers
            .Find(u => u.StoreId == storeId)
            .ToListAsync();

        return users.Select(u => new StoreUserDto
        {
            Id = u.Id,
            Name = u.Name,
            Email = u.Email,
            PhoneNumber = u.PhoneNumber,
            Role = u.Role.ToString(),
            IsActive = u.IsActive
        });
    }

    public async Task<StoreUserDto> AddStoreUserAsync(Guid storeId, AddStoreUserRequest request)
    {
        var store = await _context.Stores.Find(s => s.Id == storeId).FirstOrDefaultAsync();
        if (store == null)
            throw new InvalidOperationException("Store not found");

        var emailFilter = Builders<StoreUser>.Filter.And(
            Builders<StoreUser>.Filter.Eq(u => u.StoreId, storeId),
            Builders<StoreUser>.Filter.Regex(u => u.Email, new BsonRegularExpression($"^{request.Email}$", "i"))
        );
        var existingUser = await _context.StoreUsers.Find(emailFilter).FirstOrDefaultAsync();

        if (existingUser != null)
            throw new InvalidOperationException("User already exists");

        var user = new StoreUser
        {
            Id = Guid.NewGuid(),
            StoreId = storeId,
            Name = request.Name,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = Enum.Parse<UserRole>(request.Role),
            IsActive = true
        };

        await _context.StoreUsers.InsertOneAsync(user);

        _logger.LogInformation("New user added to store {StoreId}: {Email}", storeId, user.Email);

        return new StoreUserDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role.ToString(),
            IsActive = user.IsActive
        };
    }

    public async Task<bool> RemoveStoreUserAsync(Guid storeId, Guid userId)
    {
        var result = await _context.StoreUsers
            .DeleteOneAsync(u => u.Id == userId && u.StoreId == storeId);

        if (result.DeletedCount > 0)
            _logger.LogInformation("User {UserId} removed from store {StoreId}", userId, storeId);

        return result.DeletedCount > 0;
    }

    private static StoreDto MapToDto(Store store) => new()
    {
        Id = store.Id,
        StoreName = store.StoreName,
        OwnerName = store.OwnerName,
        Email = store.Email,
        PhoneNumber = store.PhoneNumber,
        Address = store.Address,
        City = store.City,
        State = store.State,
        PostalCode = store.PostalCode,
        Country = store.Country,
        WhatsAppPhoneNumber = store.WhatsAppPhoneNumber,
        IsBotEnabled = store.IsBotEnabled,
        Status = store.Status.ToString(),
        CreatedAt = store.CreatedAt
    };
}
