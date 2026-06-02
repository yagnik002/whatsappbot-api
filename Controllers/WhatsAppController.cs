using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using WhatsAppBot.API.Services;

namespace WhatsAppBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WhatsAppController : ControllerBase
{
    private readonly IWhatsAppService _whatsAppService;
    private readonly IConfiguration   _configuration;
    private readonly ILogger<WhatsAppController> _logger;

    public WhatsAppController(
        IWhatsAppService whatsAppService,
        IConfiguration configuration,
        ILogger<WhatsAppController> logger)
    {
        _whatsAppService = whatsAppService;
        _configuration   = configuration;
        _logger          = logger;
    }

    // ── Meta Cloud API: webhook verification (GET) ────────────────────────────
    //
    // Meta sends:  GET /api/whatsapp/webhook
    //                  ?hub.mode=subscribe
    //                  &hub.verify_token=<your-verify-token>
    //                  &hub.challenge=<random-number>
    //
    // We must echo back hub.challenge as plain text with 200 OK.
    // ─────────────────────────────────────────────────────────────────────────
    [HttpGet("webhook")]
    public IActionResult VerifyWebhook(
        [FromQuery(Name = "hub.mode")]         string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")]    string? challenge)
    {
        var expectedToken = _configuration["MetaSettings:VerifyToken"];

        if (mode == "subscribe" && verifyToken == expectedToken)
        {
            _logger.LogInformation("Meta webhook verified successfully.");
            return Content(challenge ?? "", "text/plain");
        }

        _logger.LogWarning("Meta webhook verification failed. mode={Mode} token={Token}", mode, verifyToken);
        return Forbid();
    }

    // ── Meta Cloud API: incoming messages (POST) ──────────────────────────────
    //
    // Meta sends a JSON payload. We extract the first text message and phone
    // number, then delegate to the WhatsApp service.
    // ─────────────────────────────────────────────────────────────────────────
    [HttpPost("webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReceiveMessage()
    {
        try
        {
            using var reader = new StreamReader(Request.Body);
            var rawBody = await reader.ReadToEndAsync();

            _logger.LogDebug("Meta webhook payload: {Body}", rawBody);

            var doc = JsonDocument.Parse(rawBody);
            var root = doc.RootElement;

            // Navigate: entry[0].changes[0].value.messages[0]
            if (!root.TryGetProperty("entry", out var entries)) return Ok();

            foreach (var entry in entries.EnumerateArray())
            {
                if (!entry.TryGetProperty("changes", out var changes)) continue;
                foreach (var change in changes.EnumerateArray())
                {
                    if (!change.TryGetProperty("value", out var value)) continue;

                    // Silently ack delivery/read receipts
                    if (value.TryGetProperty("statuses", out _)) return Ok();

                    if (!value.TryGetProperty("messages", out var messages)) continue;

                    foreach (var message in messages.EnumerateArray())
                    {
                        // Only process text messages
                        if (!message.TryGetProperty("type", out var typeEl) || typeEl.GetString() != "text")
                            continue;

                        var from = message.TryGetProperty("from", out var fromEl)
                            ? fromEl.GetString() ?? "" : "";

                        var text = message
                            .GetProperty("text")
                            .GetProperty("body")
                            .GetString() ?? "";

                        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(from))
                            continue;

                        _logger.LogInformation("WA message from {From}: {Text}", from, text);
                        await _whatsAppService.HandleWebhookAsync(text, from);
                    }
                }
            }

            // Meta requires 200 OK within 20 s; always respond promptly.
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Meta webhook");
            // Return 200 anyway — Meta retries on non-200 which causes duplicates
            return Ok();
        }
    }

    // ── Manual send (for testing) ─────────────────────────────────────────────
    [HttpPost("send")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest request)
    {
        if (string.IsNullOrEmpty(request.PhoneNumber) || string.IsNullOrEmpty(request.Message))
            return BadRequest("PhoneNumber and Message are required");

        var result = await _whatsAppService.SendMessageAsync(request.PhoneNumber, request.Message);
        return result
            ? Ok(new { success = true })
            : BadRequest(new { success = false, message = "Failed to send" });
    }

    // ── Manual stock alert (for cron jobs) ───────────────────────────────────
    [HttpPost("stock-alert")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendStockAlert([FromBody] StockAlertRequest request)
    {
        var result = await _whatsAppService.SendStockAlertAsync(request.StoreId, request.ProductId);
        return result ? Ok(new { success = true }) : BadRequest(new { success = false });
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
