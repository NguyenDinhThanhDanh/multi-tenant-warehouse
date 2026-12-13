using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;
using Warehouse.Infrastructure.Persistence;
using Warehouse.Infrastructure.Tenancy;

namespace Warehouse.Infrastructure.Tests.Persistence;

/// <summary>
/// Proves the guarantees that make the shared database safe: one tenant can never read or write another tenant's data.
/// </summary>
public sealed class TenantIsolationTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Tenant _contoso = Tenant.Create("contoso", "Contoso Ltd.");
    private readonly Tenant _fabrikam = Tenant.Create("fabrikam", "Fabrikam Inc.");
    private static readonly DateTimeOffset MovementOccurredAt = DateTimeOffset.Parse("2026-12-13T21:00:00Z");

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(TestContext.Current.CancellationToken);

        await using var dbContext = CreateDbContext(tenant: null);
        await dbContext.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        dbContext.Tenants.AddRange(_contoso, _fabrikam);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    [Fact]
    public async Task Queries_only_return_the_current_tenants_products()
    {
        await AddProductAsync(_contoso, "BOX");
        await AddProductAsync(_fabrikam, "PALLET");

        await using var dbContext = CreateDbContext(_contoso);
        var skus = await dbContext.Products.Select(p => p.Sku).ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["BOX"], skus);
    }

    [Fact]
    public async Task Queries_only_return_the_current_tenants_movements()
    {
        var contosoProduct = await AddProductAsync(_contoso, "BOX", receiptQuantity: 5);
        await AddProductAsync(_fabrikam, "PALLET", receiptQuantity: 5);

        await using var dbContext = CreateDbContext(_contoso);
        var productIds = await dbContext.StockMovements
            .Select(movement => movement.ProductId)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal([contosoProduct.Id], productIds);
    }

    [Fact]
    public async Task Another_tenants_product_cannot_be_found_by_id()
    {
        var product = await AddProductAsync(_fabrikam, "PALLET");

        await using var dbContext = CreateDbContext(_contoso);
        var found = await dbContext.Products.SingleOrDefaultAsync(
            p => p.Id == product.Id, TestContext.Current.CancellationToken);

        Assert.Null(found);
    }

    [Fact]
    public async Task Saving_a_product_of_another_tenant_is_refused()
    {
        await using var dbContext = CreateDbContext(_contoso);
        dbContext.Products.Add(Product.Create(_fabrikam.Id, "PALLET", "Pallet"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => dbContext.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Querying_without_a_tenant_fails_instead_of_returning_everything()
    {
        await AddProductAsync(_contoso, "BOX");

        await using var dbContext = CreateDbContext(tenant: null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => dbContext.Products.ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Different_tenants_may_use_the_same_sku()
    {
        await AddProductAsync(_contoso, "BOX");
        await AddProductAsync(_fabrikam, "BOX");

        await using var dbContext = CreateDbContext(_fabrikam);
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

    private WarehouseDbContext CreateDbContext(Tenant? tenant)
    {
        var tenantContext = new TenantContext();
        if (tenant is not null)
        {
            tenantContext.SetTenant(tenant.Id);
        }

        var options = new DbContextOptionsBuilder<WarehouseDbContext>().UseSqlite(_connection).Options;
        return new WarehouseDbContext(options, tenantContext);
    }
}
