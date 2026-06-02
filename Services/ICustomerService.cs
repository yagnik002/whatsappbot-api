namespace WhatsAppBot.API.Services;

public interface ICustomerService
{
    Task<CustomerDto> GetCustomerAsync(Guid storeId, Guid customerId);
    Task<IEnumerable<CustomerDto>> GetStoreCustomersAsync(Guid storeId);
    Task<CustomerDto> CreateCustomerAsync(Guid storeId, CreateCustomerRequest request);
    Task<CustomerDto> UpdateCustomerAsync(Guid storeId, Guid customerId, UpdateCustomerRequest request);
    Task<bool> DeleteCustomerAsync(Guid storeId, Guid customerId);
}

public class CustomerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? WhatsAppPhoneNumber { get; set; }
    public string? Address { get; set; }
    public decimal? CreditLimit { get; set; }
    public decimal CurrentBalance { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastPurchaseDate { get; set; }
}

public class CreateCustomerRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? WhatsAppPhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public decimal? CreditLimit { get; set; }
    public string? Notes { get; set; }
}

public class UpdateCustomerRequest
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public decimal? CreditLimit { get; set; }
    public string? Notes { get; set; }
}
