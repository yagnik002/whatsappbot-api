namespace WhatsAppBot.API.Services;

public interface IInventoryService
{
    Task<ProductDto> GetProductAsync(Guid storeId, Guid productId);
    Task<IEnumerable<ProductDto>> GetStoreProductsAsync(Guid storeId);
    Task<ProductDto> CreateProductAsync(Guid storeId, CreateProductRequest request);
    Task<ProductDto> UpdateProductAsync(Guid storeId, Guid productId, UpdateProductRequest request);
    Task<bool> UpdateStockAsync(Guid storeId, Guid productId, int quantity, string reason);
    Task<IEnumerable<StockHistoryDto>> GetStockHistoryAsync(Guid storeId, Guid productId);
}

public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public int Quantity { get; set; }
    public string Category { get; set; } = string.Empty;
}

public class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public int Quantity { get; set; }
    public string Category { get; set; } = string.Empty;
}

public class UpdateProductRequest
{
    public string? Name { get; set; }
    public decimal? CostPrice { get; set; }
    public decimal? SellingPrice { get; set; }
    public string? Category { get; set; }
}

public class StockHistoryDto
{
    public Guid Id { get; set; }
    public int PreviousQuantity { get; set; }
    public int NewQuantity { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}
