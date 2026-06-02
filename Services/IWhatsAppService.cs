namespace WhatsAppBot.API.Services;

public interface IWhatsAppService
{
    Task<bool> SendMessageAsync(string toPhoneNumber, string message);
    Task<bool> SendInvoiceAsync(string toPhoneNumber, Guid invoiceId);
    Task<bool> HandleWebhookAsync(string messageBody, string fromPhoneNumber);
    Task<bool> SendStockAlertAsync(Guid storeId, Guid productId);
}
