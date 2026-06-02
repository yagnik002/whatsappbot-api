using Microsoft.AspNetCore.Mvc;
using WhatsAppBot.API.Services;

namespace WhatsAppBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    // POST api/auth/customer/register
    [HttpPost("customer/register")]
    public async Task<ActionResult<AuthResponse>> CustomerRegister([FromBody] StoreRegistrationRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        _logger.LogInformation("Customer registration attempt for store: {StoreName}", request.StoreName);
        var response = await _authService.RegisterStoreAsync(request);

        return response.Success ? Ok(response) : BadRequest(response);
    }

    // POST api/auth/customer/login
    [HttpPost("customer/login")]
    public async Task<ActionResult<AuthResponse>> CustomerLogin([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        _logger.LogInformation("Customer login attempt for email: {Email}", request.Email);
        var response = await _authService.CustomerLoginAsync(request);

        return response.Success ? Ok(response) : Unauthorized(response);
    }

    // POST api/auth/owner/register
    // Validates a secret register key from config — nothing is stored in DB
    [HttpPost("owner/register")]
    public ActionResult<AuthResponse> OwnerRegister([FromBody] OwnerRegisterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var response = _authService.SystemOwnerRegisterAsync(request);

        return response.Success ? Ok(response) : Unauthorized(response);
    }

    // POST api/auth/owner/login
    // Validates email + password against config — no DB involved
    [HttpPost("owner/login")]
    public ActionResult<AuthResponse> OwnerLogin([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        _logger.LogInformation("Owner login attempt for email: {Email}", request.Email);
        var response = _authService.SystemOwnerLoginAsync(request);

        return response.Success ? Ok(response) : Unauthorized(response);
    }
}
