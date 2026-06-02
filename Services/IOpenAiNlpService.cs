namespace WhatsAppBot.API.Services;

/// <summary>
/// Parsed intent from a natural-language WhatsApp message.
/// </summary>
public class ParsedIntent
{
    /// <summary>
    /// One of: add_stock | remove_stock | check_stock | today_sales |
    ///         add_product | invoice_request | balance_check | unknown
    /// </summary>
    public string Action { get; set; } = "unknown";

    public string? ProductName { get; set; }
    public int?    Quantity    { get; set; }
    public string? Unit        { get; set; }
    public string? Raw         { get; set; }   // original message for fallback
    public string? ReplyHint   { get; set; }   // friendly clarification if ambiguous
}

public interface IOpenAiNlpService
{
    /// <summary>
    /// Parses a raw WhatsApp message into a structured <see cref="ParsedIntent"/>.
    /// </summary>
    Task<ParsedIntent> ParseMessageAsync(string message);
}
