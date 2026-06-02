using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppBot.API.Services;

namespace WhatsAppBot.API.Controllers;

[ApiController]
[Route("api/stores/{storeId}/invoices")]
[Authorize]
public class InvoiceController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;
    private readonly ILogger<InvoiceController> _logger;

    public InvoiceController(IInvoiceService invoiceService, ILogger<InvoiceController> logger)
    {
        _invoiceService = invoiceService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<InvoiceDto>>> GetInvoices(Guid storeId)
    {
        var invoices = await _invoiceService.GetStoreInvoicesAsync(storeId);
        return Ok(invoices);
    }

    [HttpGet("{invoiceId}")]
    public async Task<ActionResult<InvoiceDto>> GetInvoice(Guid storeId, Guid invoiceId)
    {
        try
        {
            var invoice = await _invoiceService.GetInvoiceAsync(storeId, invoiceId);
            return Ok(invoice);
        }
        catch
        {
            return NotFound();
        }
    }

    [HttpPost]
    public async Task<ActionResult<InvoiceDto>> CreateInvoice(Guid storeId, [FromBody] CreateInvoiceRequest request)
    {
        try
        {
            var invoice = await _invoiceService.CreateInvoiceAsync(storeId, request);
            return CreatedAtAction(nameof(GetInvoice), new { storeId, invoiceId = invoice.Id }, invoice);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{invoiceId}")]
    public async Task<ActionResult<InvoiceDto>> UpdateInvoice(Guid storeId, Guid invoiceId, [FromBody] UpdateInvoiceRequest request)
    {
        try
        {
            var invoice = await _invoiceService.UpdateInvoiceAsync(storeId, invoiceId, request);
            return Ok(invoice);
        }
        catch
        {
            return NotFound();
        }
    }

    [HttpPost("{invoiceId}/send-whatsapp")]
    public async Task<ActionResult<object>> SendViaWhatsApp(Guid storeId, Guid invoiceId)
    {
        var result = await _invoiceService.SendInvoiceViaWhatsAppAsync(storeId, invoiceId);
        if (!result)
            return BadRequest(new { message = "Failed to send invoice" });

        return Ok(new { success = true, message = "Invoice sent via WhatsApp" });
    }

    [HttpPost("{invoiceId}/mark-paid")]
    public async Task<ActionResult<object>> MarkAsPaid(Guid storeId, Guid invoiceId, [FromBody] MarkAsPaidRequest request)
    {
        var result = await _invoiceService.MarkAsPaidAsync(storeId, invoiceId, request.PaidAmount);
        if (!result)
            return NotFound();

        return Ok(new { success = true, message = "Invoice marked as paid" });
    }
}

public class MarkAsPaidRequest
{
    public decimal PaidAmount { get; set; }
}
