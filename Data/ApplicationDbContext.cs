using MongoDB.Driver;
using WhatsAppBot.API.Models;

namespace WhatsAppBot.API.Data;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IConfiguration configuration)
    {
        var connectionString = configuration["MongoDB:ConnectionString"];
        var databaseName = configuration["MongoDB:DatabaseName"];
        var settings = MongoClientSettings.FromConnectionString(connectionString);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        settings.SslSettings = new SslSettings { CheckCertificateRevocation = false };
        var client = new MongoClient(settings);
        _database = client.GetDatabase(databaseName);
    }

    public IMongoCollection<Store> Stores => _database.GetCollection<Store>("stores");
    public IMongoCollection<StoreUser> StoreUsers => _database.GetCollection<StoreUser>("storeUsers");
    public IMongoCollection<Product> Products => _database.GetCollection<Product>("products");
    public IMongoCollection<Invoice> Invoices => _database.GetCollection<Invoice>("invoices");
    public IMongoCollection<Customer> Customers => _database.GetCollection<Customer>("customers");
    public IMongoCollection<StockHistory> StockHistories => _database.GetCollection<StockHistory>("stockHistories");
    public IMongoCollection<StoreTransaction> StoreTransactions => _database.GetCollection<StoreTransaction>("storeTransactions");
}
