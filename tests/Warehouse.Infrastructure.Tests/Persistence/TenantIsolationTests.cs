using Microsoft.EntityFrameworkCore;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;
using Warehouse.Infrastructure.Persistence;
using Warehouse.Infrastructure.Tests.Support;

namespace Warehouse.Infrastructure.Tests.Persistence;

/// <summary>
/// Proves the guarantees that make the shared database safe: one tenant can never read or write another tenant's data.
/// </summary>
public sealed class TenantIsolationTests : IAsyncLifetime
{
    private static readonly DateTimeOffset MovementOccurredAt = DateTimeOffset.Parse("2026-12-13T21:00:00Z");

    private readonly SqliteTestDatabase _database = new();

    private Tenant Contoso => _database.Contoso;

    private Tenant Fabrikam => _database.Fabrikam;

    public async ValueTask InitializeAsync() => await _database.InitializeAsync(TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task Queries_only_return_the_current_tenants_products()
    {
        await AddProductAsync(Contoso, "BOX");
        await AddProductAsync(Fabrikam, "PALLET");

        await using var dbContext = CreateDbContext(Contoso);
        var skus = await dbContext.Products.Select(p => p.Sku).ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["BOX"], skus);
    }

    [Fact]
    public async Task Queries_only_return_the_current_tenants_movements()
    {
        var contosoProduct = await AddProductAsync(Contoso, "BOX", receiptQuantity: 5);
        await AddProductAsync(Fabrikam, "PALLET", receiptQuantity: 5);

        await using var dbContext = CreateDbContext(Contoso);
        var productIds = await dbContext.StockMovements
            .Select(movement => movement.ProductId)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal([contosoProduct.Id], productIds);
    }

    [Fact]
    public async Task Another_tenants_product_cannot_be_found_by_id()
    {
        var product = await AddProductAsync(Fabrikam, "PALLET");

        await using var dbContext = CreateDbContext(Contoso);
        var found = await dbContext.Products.SingleOrDefaultAsync(
            p => p.Id == product.Id, TestContext.Current.CancellationToken);

        Assert.Null(found);
    }

    [Fact]
    public async Task Saving_a_product_of_another_tenant_is_refused()
    {
        await using var dbContext = CreateDbContext(Contoso);
        dbContext.Products.Add(Product.Create(Fabrikam.Id, "PALLET", "Pallet"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => dbContext.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Querying_without_a_tenant_fails_instead_of_returning_everything()
    {
        await AddProductAsync(Contoso, "BOX");

        await using var dbContext = CreateDbContext(tenant: null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => dbContext.Products.ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Different_tenants_may_use_the_same_sku()
    {
        await AddProductAsync(Contoso, "BOX");
        await AddProductAsync(Fabrikam, "BOX");

        await using var dbContext = CreateDbContext(Fabrikam);
        Assert.Equal(1, await dbContext.Products.CountAsync(TestContext.Current.CancellationToken));
    }

    private async Task<Product> AddProductAsync(Tenant tenant, string sku, int? receiptQuantity = null)
    {
        await using var dbContext = CreateDbContext(tenant);
        var product = Product.Create(tenant.Id, sku, $"{sku} for {tenant.Name}");
        if (receiptQuantity is { } quantity)
        {
            product.ReceiveStock(quantity, MovementOccurredAt);
        }

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return product;
    }

    private WarehouseDbContext CreateDbContext(Tenant? tenant) => _database.CreateDbContext(tenant);
}
