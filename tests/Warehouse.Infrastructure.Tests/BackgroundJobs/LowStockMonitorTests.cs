using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Warehouse.Application;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;
using Warehouse.Infrastructure.BackgroundJobs;
using Warehouse.Infrastructure.Tests.Support;

namespace Warehouse.Infrastructure.Tests.BackgroundJobs;

/// <summary>
/// Runs the job with the app's real service registrations (only the database is swapped),
/// to prove it opens one scope per tenant and that each tenant only sees its own stock.
/// </summary>
public sealed class LowStockMonitorTests : IAsyncLifetime
{
    private readonly SqliteTestDatabase _database = new();
    private readonly WarningCollector _warnings = new(typeof(LowStockMonitor).FullName!);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await _database.InitializeAsync(Ct);

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task Reports_low_stock_for_each_tenant_separately()
    {
        await AddProductAsync(_database.Contoso, "LOW", quantity: 2);
        await AddProductAsync(_database.Contoso, "FULL", quantity: 50);
        await AddProductAsync(_database.Fabrikam, "EMPTY", quantity: 0);

        await using var services = BuildServices(threshold: 10);
        var monitor = services.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<LowStockMonitor>().Single();

        await monitor.CheckAllTenantsAsync(Ct);

        Assert.Equal(
            [
                "Low stock for tenant contoso: LOW has 2 unit(s) left",
                "Low stock for tenant fabrikam: EMPTY has 0 unit(s) left",
            ],
            _warnings.Messages);
    }

    private ServiceProvider BuildServices(int threshold)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Warehouse"] = "replaced-in-tests",
                ["BackgroundJobs:LowStockMonitor:Threshold"] = threshold.ToString(System.Globalization.CultureInfo.InvariantCulture),
            })
            .Build();

        var services = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(_warnings))
            .AddApplication()
            .AddInfrastructure(configuration);

        _database.ReplaceDatabaseIn(services);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    private async Task AddProductAsync(Tenant tenant, string sku, int quantity)
    {
        await using var dbContext = _database.CreateDbContext(tenant);
        var product = Product.Create(tenant.Id, sku, sku);
        if (quantity > 0)
        {
            dbContext.StockMovements.Add(product.ReceiveStock(quantity, DateTime.UtcNow));
        }

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(Ct);
    }
}
