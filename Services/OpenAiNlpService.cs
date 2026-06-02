using OpenAI;
using OpenAI.Chat;
using System.Text.Json;

namespace WhatsAppBot.API.Services;

/// <summary>
/// Uses OpenAI gpt-4o-mini to parse natural-language WhatsApp messages into
/// structured ERP intents that the bot can act on.
///
/// Example inputs → outputs
///   "add 50 pepsi in stock"          → { action:"add_stock",    product:"pepsi",   quantity:50 }
///   "remove 10 bottles of coca cola" → { action:"remove_stock", product:"coca cola", quantity:10 }
///   "how many pepsi left?"           → { action:"check_stock",  product:"pepsi" }
///   "today sales"                    → { action:"today_sales" }
///   "my invoice"                     → { action:"invoice_request" }
/// </summary>
public class OpenAiNlpService : IOpenAiNlpService
{
    private readonly ChatClient _chatClient;
    private readonly ILogger<OpenAiNlpService> _logger;

    private const string SystemPrompt = """
        You are an ERP assistant that parses WhatsApp messages from shop owners or customers.
        Always reply with ONLY valid JSON matching this schema — no prose, no markdown fences:

        {
          "action":      string,   // one of: add_stock | remove_stock | check_stock | today_sales | add_product | invoice_request | balance_check | unknown
          "product":     string?,  // product name (null if not applicable)
          "quantity":    number?,  // integer quantity (null if not mentioned)
          "unit":        string?,  // unit like "bottles", "kg", "pcs" (null if not mentioned)
          "reply_hint":  string?   // friendly 1-line clarification request if the message is ambiguous (null if clear)
        }

        Rules:
        - Normalise product names to lowercase.
        - For stock additions ("add X Y", "X Y added", "received X Y") use add_stock.
        - For stock removals ("sold X Y", "remove X Y", "used X Y") use remove_stock.
        - For stock queries ("how many X", "check X", "X stock") use check_stock.
        - "sales", "today sales", "revenue" → today_sales.
        - "invoice", "bill", "receipt" → invoice_request.
        - "balance", "due", "amount" → balance_check.
        - If you cannot determine intent, use unknown with a helpful reply_hint.
        """;

    public OpenAiNlpService(IConfiguration configuration, ILogger<OpenAiNlpService> logger)
    {
        _logger = logger;
        var apiKey = configuration["OpenAiSettings:ApiKey"]
            ?? throw new InvalidOperationException("OpenAiSettings:ApiKey is missing");
        var model = configuration["OpenAiSettings:Model"] ?? "gpt-4o-mini";

        var openAiClient = new OpenAIClient(apiKey);
        _chatClient = openAiClient.GetChatClient(model);
    }

    public async Task<ParsedIntent> ParseMessageAsync(string message)
    {
        try
        {
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(SystemPrompt),
                new UserChatMessage(message)
            };

            var completion = await _chatClient.CompleteChatAsync(messages);
            var json = completion.Value.Content[0].Text.Trim();

            _logger.LogDebug("OpenAI NLP response for '{Msg}': {Json}", message, json);

            var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            return new ParsedIntent
            {
                Action      = root.TryGetProperty("action",     out var a) ? a.GetString() ?? "unknown" : "unknown",
                ProductName = root.TryGetProperty("product",    out var p) ? p.GetString() : null,
                Quantity    = root.TryGetProperty("quantity",   out var q) && q.ValueKind == JsonValueKind.Number ? q.GetInt32() : null,
                Unit        = root.TryGetProperty("unit",       out var u) ? u.GetString() : null,
                ReplyHint   = root.TryGetProperty("reply_hint", out var r) ? r.GetString() : null,
                Raw         = message
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OpenAI NLP parse failed for message: {Msg}", message);
            return new ParsedIntent { Action = "unknown", Raw = message };
        }
    }
}
