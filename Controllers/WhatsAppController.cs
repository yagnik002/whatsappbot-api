using Microsoft.AspNetCore.Mvc;
using WhatsAppBot.API.Services;

namespace WhatsAppBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WhatsAppController : ControllerBase
{
    private readonly IWhatsAppService _whatsAppService;
    private readonly ILogger<WhatsAppController> _logger;

    public WhatsAppController(IWhatsAppService whatsAppService, ILogger<WhatsAppController> logger)
    {
        _whatsAppService = whatsAppService;
        _logger = logger;
    }

    /// <summary>
    /// Webhook endpoint — Twilio POSTs here when a WhatsApp message is received.
    /// Set this URL in Twilio Console → Messaging → Sandbox/Sender settings.
    /// </summary>
    [HttpPost("webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReceiveMessage()
    {
        try
        {
            var form            = await Request.ReadFormAsync();
            var messageBody     = form["Body"].ToString();
            var fromPhoneNumber = form["From"].ToString(); // e.g. "whatsapp:+919876543210"

            if (string.IsNullOrWhiteSpace(messageBody) || string.IsNullOrWhiteSpace(fromPhoneNumber))
                return BadRequest("Missing Body or From fields");

            _logger.LogInformation("WA webhook from {From}: {Body}", fromPhoneNumber, messageBody);

            await _whatsAppService.HandleWebhookAsync(messageBody, fromPhoneNumber);

            // Twilio expects a 200 OK; optionally return TwiML but not required for async handling
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing webhook");
            return BadRequest();
        }
    }

    /// <summary>
    /// GET webhook — used by some verification flows; returns 200 OK.
    /// </summary>
    [HttpGet("webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult VerifyWebhook()
    {
        _logger.LogInformation("Webhook GET verification request");
        return Ok();
    }

    /// <summary>
    /// Test endpoint — manually send a WhatsApp message to any number.
    /// </summary>
    [HttpPost("send")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest request)
    {
        if (string.IsNullOrEmpty(request.PhoneNumber) || string.IsNullOrEmpty(request.Message))
            return BadRequest("Phone number and message are required");

        var result = await _whatsAppService.SendMessageAsync(request.PhoneNumber, request.Message);

        if (!result)
            return BadRequest(new { success = false, message = "Failed to send message" });

        return Ok(new { success = true, message = "Message sent" });
    }

    /// <summary>
    /// Manually trigger a stock alert for a product (useful for cron jobs / background tasks).
    /// </summary>
    [HttpPost("stock-alert")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendStockAlert([FromBody] StockAlertRequest request)
    {
        var result = await _whatsAppService.SendStockAlertAsync(request.StoreId, request.ProductId);
        if (!result)
            return BadRequest(new { success = false, message = "Failed to send stock alert" });

        return Ok(new { success = true, message = "Stock alert sent" });
    }
}

public class SendMessageRequest
{
    public string PhoneNumber { get; set; } = string.Empty;
    public string Message     { get; set; } = string.Empty;
}

public class StockAlertRequest
{
    public Guid StoreId   { get; set; }
    public Guid ProductId { get; set; }
}
