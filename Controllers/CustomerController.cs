using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppBot.API.Services;

namespace WhatsAppBot.API.Controllers;

[ApiController]
[Route("api/stores/{storeId}/customers")]
[Authorize]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(ICustomerService customerService, ILogger<CustomerController> logger)
    {
        _customerService = customerService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CustomerDto>>> GetCustomers(Guid storeId)
    {
        var customers = await _customerService.GetStoreCustomersAsync(storeId);
        return Ok(customers);
    }

    [HttpGet("{customerId}")]
    public async Task<ActionResult<CustomerDto>> GetCustomer(Guid storeId, Guid customerId)
    {
        try
        {
            var customer = await _customerService.GetCustomerAsync(storeId, customerId);
            return Ok(customer);
        }
        catch
        {
            return NotFound();
        }
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> CreateCustomer(Guid storeId, [FromBody] CreateCustomerRequest request)
    {
        try
        {
            var customer = await _customerService.CreateCustomerAsync(storeId, request);
            return CreatedAtAction(nameof(GetCustomer), new { storeId, customerId = customer.Id }, customer);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{customerId}")]
    public async Task<ActionResult<CustomerDto>> UpdateCustomer(Guid storeId, Guid customerId, [FromBody] UpdateCustomerRequest request)
    {
        try
        {
            var customer = await _customerService.UpdateCustomerAsync(storeId, customerId, request);
            return Ok(customer);
        }
        catch
        {
            return NotFound();
        }
    }

    [HttpDelete("{customerId}")]
    public async Task<ActionResult<object>> DeleteCustomer(Guid storeId, Guid customerId)
    {
        var result = await _customerService.DeleteCustomerAsync(storeId, customerId);
        if (!result)
            return NotFound();

        return Ok(new { success = true, message = "Customer deleted" });
    }
}
