using MongoDB.Driver;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Data;

public static class MongoDbInitializer
{
    public static async Task InitializeAsync(MongoDbContext context)
    {
        await CreateStoreIndexesAsync(context);
        await CreateStoreUserIndexesAsync(context);
        await CreateProductIndexesAsync(context);
        await CreateInvoiceIndexesAsync(context);
        await CreateCustomerIndexesAsync(context);
        await CreateStockHistoryIndexesAsync(context);
        await CreateStoreTransactionIndexesAsync(context);
    }

    private static async Task CreateStoreIndexesAsync(MongoDbContext context)
    {
        var indexes = new[]
        {
            new CreateIndexModel<Store>(
                Builders<Store>.IndexKeys.Ascending(s => s.Email),
                new CreateIndexOptions { Unique = true, Name = "idx_stores_email" })
        };
        await context.Stores.Indexes.CreateManyAsync(indexes);
    }

    private static async Task CreateStoreUserIndexesAsync(MongoDbContext context)
    {
        var indexes = new[]
        {
            new CreateIndexModel<StoreUser>(
                Builders<StoreUser>.IndexKeys
                    .Ascending(u => u.StoreId)
                    .Ascending(u => u.Email),
                new CreateIndexOptions { Unique = true, Name = "idx_storeusers_storeid_email" }),
            new CreateIndexModel<StoreUser>(
                Builders<StoreUser>.IndexKeys.Ascending(u => u.StoreId),
                new CreateIndexOptions { Name = "idx_storeusers_storeid" })
        };
        await context.StoreUsers.Indexes.CreateManyAsync(indexes);
    }

    private static async Task CreateProductIndexesAsync(MongoDbContext context)
    {
        var indexes = new[]
        {
            new CreateIndexModel<Product>(
                Builders<Product>.IndexKeys
                    .Ascending(p => p.StoreId)
                    .Ascending(p => p.SKU),
                new CreateIndexOptions { Unique = true, Name = "idx_products_storeid_sku" }),
            new CreateIndexModel<Product>(
                Builders<Product>.IndexKeys.Ascending(p => p.StoreId),
                new CreateIndexOptions { Name = "idx_products_storeid" })
        };
        await context.Products.Indexes.CreateManyAsync(indexes);
    }

    private static async Task CreateInvoiceIndexesAsync(MongoDbContext context)
    {
        var indexes = new[]
        {
            new CreateIndexModel<Invoice>(
                Builders<Invoice>.IndexKeys
                    .Ascending(i => i.StoreId)
                    .Ascending(i => i.InvoiceNumber),
                new CreateIndexOptions { Unique = true, Name = "idx_invoices_storeid_number" }),
            new CreateIndexModel<Invoice>(
                Builders<Invoice>.IndexKeys.Ascending(i => i.StoreId),
                new CreateIndexOptions { Name = "idx_invoices_storeid" })
        };
        await context.Invoices.Indexes.CreateManyAsync(indexes);
    }

    private static async Task CreateCustomerIndexesAsync(MongoDbContext context)
    {
        var indexes = new[]
        {
            new CreateIndexModel<Customer>(
                Builders<Customer>.IndexKeys
                    .Ascending(c => c.StoreId)
                    .Ascending(c => c.PhoneNumber),
                new CreateIndexOptions { Unique = true, Name = "idx_customers_storeid_phone" }),
            new CreateIndexModel<Customer>(
                Builders<Customer>.IndexKeys.Ascending(c => c.StoreId),
                new CreateIndexOptions { Name = "idx_customers_storeid" })
        };
        await context.Customers.Indexes.CreateManyAsync(indexes);
    }

    private static async Task CreateStockHistoryIndexesAsync(MongoDbContext context)
    {
        var indexes = new[]
        {
            new CreateIndexModel<StockHistory>(
                Builders<StockHistory>.IndexKeys
                    .Ascending(h => h.StoreId)
                    .Ascending(h => h.ProductId),
                new CreateIndexOptions { Name = "idx_stockhistory_storeid_productid" })
        };
        await context.StockHistories.Indexes.CreateManyAsync(indexes);
    }

    private static async Task CreateStoreTransactionIndexesAsync(MongoDbContext context)
    {
        var indexes = new[]
        {
            new CreateIndexModel<StoreTransaction>(
                Builders<StoreTransaction>.IndexKeys.Ascending(t => t.StoreId),
                new CreateIndexOptions { Name = "idx_transactions_storeid" })
        };
        await context.StoreTransactions.Indexes.CreateManyAsync(indexes);
    }
}
