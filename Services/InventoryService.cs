using MongoDB.Driver;
using WhatsAppBot.API.Data;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Services;

public class InventoryService : IInventoryService
{
    private readonly MongoDbContext _context;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(MongoDbContext context, ILogger<InventoryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ProductDto> GetProductAsync(Guid storeId, Guid productId)
    {
        var product = await _context.Products
            .Find(p => p.Id == productId && p.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (product == null)
            throw new InvalidOperationException("Product not found");

        return MapToDto(product);
    }

    public async Task<IEnumerable<ProductDto>> GetStoreProductsAsync(Guid storeId)
    {
        var products = await _context.Products
            .Find(p => p.StoreId == storeId && p.IsActive)
            .ToListAsync();

        return products.Select(MapToDto);
    }

    public async Task<ProductDto> CreateProductAsync(Guid storeId, CreateProductRequest request)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            StoreId = storeId,
            Name = request.Name,
            Description = request.Description,
            SKU = request.SKU,
            Barcode = request.Barcode,
            CostPrice = request.CostPrice,
            SellingPrice = request.SellingPrice,
            Quantity = request.Quantity,
            Category = request.Category,
            IsActive = true
        };

        await _context.Products.InsertOneAsync(product);

        _logger.LogInformation("Product created: {SKU} in store {StoreId}", product.SKU, storeId);
        return MapToDto(product);
    }

    public async Task<ProductDto> UpdateProductAsync(Guid storeId, Guid productId, UpdateProductRequest request)
    {
        var product = await _context.Products
            .Find(p => p.Id == productId && p.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (product == null)
            throw new InvalidOperationException("Product not found");

        if (!string.IsNullOrEmpty(request.Name)) product.Name = request.Name;
        if (request.CostPrice.HasValue) product.CostPrice = request.CostPrice.Value;
        if (request.SellingPrice.HasValue) product.SellingPrice = request.SellingPrice.Value;
        if (!string.IsNullOrEmpty(request.Category)) product.Category = request.Category;

        product.UpdatedAt = DateTime.UtcNow;
        await _context.Products.ReplaceOneAsync(p => p.Id == productId, product);

        _logger.LogInformation("Product updated: {SKU} in store {StoreId}", product.SKU, storeId);
        return MapToDto(product);
    }

    public async Task<bool> UpdateStockAsync(Guid storeId, Guid productId, int quantity, string reason)
    {
        var product = await _context.Products
            .Find(p => p.Id == productId && p.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (product == null)
            return false;

        var previousQuantity = product.Quantity;
        product.Quantity += quantity;

        var stockHistory = new StockHistory
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            StoreId = storeId,
            PreviousQuantity = previousQuantity,
            NewQuantity = product.Quantity,
            QuantityChanged = quantity,
            TransactionType = quantity > 0 ? StockTransactionType.Purchase : StockTransactionType.Sale,
            Reason = reason
        };

        await _context.Products.ReplaceOneAsync(p => p.Id == productId, product);
        await _context.StockHistories.InsertOneAsync(stockHistory);

        _logger.LogInformation("Stock updated for product {ProductId}: {Quantity} units", productId, quantity);
        return true;
    }

    public async Task<IEnumerable<StockHistoryDto>> GetStockHistoryAsync(Guid storeId, Guid productId)
    {
        var histories = await _context.StockHistories
            .Find(h => h.ProductId == productId && h.StoreId == storeId)
            .ToListAsync();

        return histories.Select(h => new StockHistoryDto
        {
            Id = h.Id,
            PreviousQuantity = h.PreviousQuantity,
            NewQuantity = h.NewQuantity,
            TransactionType = h.TransactionType.ToString(),
            Reason = h.Reason,
            CreatedAt = h.CreatedAt
        });
    }

    private static ProductDto MapToDto(Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        SKU = product.SKU,
        CostPrice = product.CostPrice,
        SellingPrice = product.SellingPrice,
        Quantity = product.Quantity,
        Category = product.Category
    };
}
