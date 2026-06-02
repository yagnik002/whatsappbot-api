using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppBot.API.Services;

namespace WhatsAppBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StoreController : ControllerBase
{
    private readonly IStoreService _storeService;
    private readonly ILogger<StoreController> _logger;

    public StoreController(IStoreService storeService, ILogger<StoreController> logger)
    {
        _storeService = storeService;
        _logger = logger;
    }

    [HttpGet("{storeId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StoreDto>> GetStore(Guid storeId)
    {
        try
        {
            var store = await _storeService.GetStoreAsync(storeId);
            return Ok(store);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error getting store: {ex.Message}");
            return NotFound(new { message = "Store not found" });
        }
    }

    [HttpPut("{storeId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StoreDto>> UpdateStore(Guid storeId, [FromBody] UpdateStoreRequest request)
    {
        try
        {
            var store = await _storeService.UpdateStoreAsync(storeId, request);
            return Ok(store);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error updating store: {ex.Message}");
            return NotFound(new { message = "Store not found" });
        }
    }

    [HttpPost("{storeId}/enable-bot")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<object>> EnableBot(Guid storeId, [FromBody] EnableBotRequest request)
    {
        var result = await _storeService.EnableWhatsAppBotAsync(storeId, request.WhatsAppPhoneNumber);
        if (!result)
            return BadRequest(new { message = "Failed to enable bot" });

        return Ok(new { success = true, message = "Bot enabled successfully" });
    }

    [HttpPost("{storeId}/disable-bot")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<object>> DisableBot(Guid storeId)
    {
        var result = await _storeService.DisableWhatsAppBotAsync(storeId);
        if (!result)
            return BadRequest(new { message = "Failed to disable bot" });

        return Ok(new { success = true, message = "Bot disabled successfully" });
    }

    [HttpGet("{storeId}/users")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<StoreUserDto>>> GetUsers(Guid storeId)
    {
        var users = await _storeService.GetStoreUsersAsync(storeId);
        return Ok(users);
    }

    [HttpPost("{storeId}/users")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StoreUserDto>> AddUser(Guid storeId, [FromBody] AddStoreUserRequest request)
    {
        try
        {
            var user = await _storeService.AddStoreUserAsync(storeId, request);
            return CreatedAtAction(nameof(GetUsers), new { storeId }, user);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error adding user: {ex.Message}");
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{storeId}/users/{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<object>> RemoveUser(Guid storeId, Guid userId)
    {
        var result = await _storeService.RemoveStoreUserAsync(storeId, userId);
        if (!result)
            return NotFound(new { message = "User not found" });

        return Ok(new { success = true, message = "User removed successfully" });
    }
}

public class EnableBotRequest
{
    public string WhatsAppPhoneNumber { get; set; } = string.Empty;
}
