using MongoDB.Driver;
using WhatsAppBot.API.Data;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Services;

public class CustomerService : ICustomerService
{
    private readonly MongoDbContext _context;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(MongoDbContext context, ILogger<CustomerService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<CustomerDto> GetCustomerAsync(Guid storeId, Guid customerId)
    {
        var customer = await _context.Customers
            .Find(c => c.Id == customerId && c.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (customer == null)
            throw new InvalidOperationException("Customer not found");

        return MapToDto(customer);
    }

    public async Task<IEnumerable<CustomerDto>> GetStoreCustomersAsync(Guid storeId)
    {
        var customers = await _context.Customers
            .Find(c => c.StoreId == storeId && c.IsActive)
            .ToListAsync();

        return customers.Select(MapToDto);
    }

    public async Task<CustomerDto> CreateCustomerAsync(Guid storeId, CreateCustomerRequest request)
    {
        var existing = await _context.Customers
            .Find(c => c.StoreId == storeId && c.PhoneNumber == request.PhoneNumber)
            .FirstOrDefaultAsync();

        if (existing != null)
            throw new InvalidOperationException("Customer already exists");

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            StoreId = storeId,
            Name = request.Name,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            WhatsAppPhoneNumber = request.WhatsAppPhoneNumber,
            Address = request.Address,
            City = request.City,
            State = request.State,
            PostalCode = request.PostalCode,
            CreditLimit = request.CreditLimit,
            Notes = request.Notes,
            IsActive = true
        };

        await _context.Customers.InsertOneAsync(customer);

        _logger.LogInformation("Customer created: {Name} in store {StoreId}", customer.Name, storeId);
        return MapToDto(customer);
    }

    public async Task<CustomerDto> UpdateCustomerAsync(Guid storeId, Guid customerId, UpdateCustomerRequest request)
    {
        var customer = await _context.Customers
            .Find(c => c.Id == customerId && c.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (customer == null)
            throw new InvalidOperationException("Customer not found");

        if (!string.IsNullOrEmpty(request.Name)) customer.Name = request.Name;
        if (!string.IsNullOrEmpty(request.Email)) customer.Email = request.Email;
        if (!string.IsNullOrEmpty(request.PhoneNumber)) customer.PhoneNumber = request.PhoneNumber;
        if (!string.IsNullOrEmpty(request.Address)) customer.Address = request.Address;
        if (request.CreditLimit.HasValue) customer.CreditLimit = request.CreditLimit.Value;
        if (!string.IsNullOrEmpty(request.Notes)) customer.Notes = request.Notes;

        customer.UpdatedAt = DateTime.UtcNow;
        await _context.Customers.ReplaceOneAsync(c => c.Id == customerId, customer);

        _logger.LogInformation("Customer updated: {Name} in store {StoreId}", customer.Name, storeId);
        return MapToDto(customer);
    }

    public async Task<bool> DeleteCustomerAsync(Guid storeId, Guid customerId)
    {
        var customer = await _context.Customers
            .Find(c => c.Id == customerId && c.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (customer == null)
            return false;

        customer.IsActive = false;
        customer.UpdatedAt = DateTime.UtcNow;
        await _context.Customers.ReplaceOneAsync(c => c.Id == customerId, customer);

        _logger.LogInformation("Customer deleted: {Name} in store {StoreId}", customer.Name, storeId);
        return true;
    }

    private static CustomerDto MapToDto(Customer customer) => new()
    {
        Id = customer.Id,
        Name = customer.Name,
        Email = customer.Email,
        PhoneNumber = customer.PhoneNumber,
        WhatsAppPhoneNumber = customer.WhatsAppPhoneNumber,
        Address = customer.Address,
        CreditLimit = customer.CreditLimit,
        CurrentBalance = customer.CurrentBalance,
        IsActive = customer.IsActive,
        LastPurchaseDate = customer.LastPurchaseDate
    };
}
