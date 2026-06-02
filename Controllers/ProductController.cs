using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppBot.API.Services;

namespace WhatsAppBot.API.Controllers;

[ApiController]
[Route("api/stores/{storeId}/products")]
[Authorize]
public class ProductController : ControllerBase
{
    private readonly IInventoryService _inventoryService;
    private readonly ILogger<ProductController> _logger;

    public ProductController(IInventoryService inventoryService, ILogger<ProductController> logger)
    {
        _inventoryService = inventoryService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetProducts(Guid storeId)
    {
        var products = await _inventoryService.GetStoreProductsAsync(storeId);
        return Ok(products);
    }

    [HttpGet("{productId}")]
    public async Task<ActionResult<ProductDto>> GetProduct(Guid storeId, Guid productId)
    {
        try
        {
            var product = await _inventoryService.GetProductAsync(storeId, productId);
            return Ok(product);
        }
        catch
        {
            return NotFound();
        }
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> CreateProduct(Guid storeId, [FromBody] CreateProductRequest request)
    {
        var product = await _inventoryService.CreateProductAsync(storeId, request);
        return CreatedAtAction(nameof(GetProduct), new { storeId, productId = product.Id }, product);
    }

    [HttpPut("{productId}")]
    public async Task<ActionResult<ProductDto>> UpdateProduct(Guid storeId, Guid productId, [FromBody] UpdateProductRequest request)
    {
        try
        {
            var product = await _inventoryService.UpdateProductAsync(storeId, productId, request);
            return Ok(product);
        }
        catch
        {
            return NotFound();
        }
    }

    [HttpPost("{productId}/stock")]
    public async Task<ActionResult<object>> UpdateStock(Guid storeId, Guid productId, [FromBody] UpdateStockRequest request)
    {
        var result = await _inventoryService.UpdateStockAsync(storeId, productId, request.Quantity, request.Reason);
        if (!result)
            return NotFound();

        return Ok(new { success = true, message = "Stock updated" });
    }

    [HttpGet("{productId}/stock-history")]
    public async Task<ActionResult<IEnumerable<StockHistoryDto>>> GetStockHistory(Guid storeId, Guid productId)
    {
        var history = await _inventoryService.GetStockHistoryAsync(storeId, productId);
        return Ok(history);
    }
}

public class UpdateStockRequest
{
    public int Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
}
