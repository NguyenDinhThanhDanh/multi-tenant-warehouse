using Warehouse.Application.Common;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;
using Warehouse.Infrastructure.Persistence.Repositories;
using Warehouse.Infrastructure.Tests.Support;

namespace Warehouse.Infrastructure.Tests.Persistence;

public sealed class StockLedgerQueryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    private readonly SqliteTestDatabase _database = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await _database.InitializeAsync(Ct);

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Theory]
    [InlineData(3)]
    [InlineData(30)]
    public async Task Ledger_with_product_details_costs_two_queries_whatever_the_number_of_products(int productCount)
    {
        await SeedAsync(_database.Contoso, productCount);
        var counter = new CommandCounter();

        await using var dbContext = _database.CreateDbContext(_database.Contoso, counter);
        var page = await new StockMovementRepository(dbContext).ListAsync(new PageRequest(1, 100), Ct);

        Assert.Equal(productCount * 2, page.Items.Count);
        Assert.All(page.Items, movement => Assert.StartsWith("SKU-", movement.Sku));
        Assert.Equal(2, counter.Count); // One COUNT, one page with a JOIN. With N+1 it would be 2 + productCount.
    }

    [Fact]
    public async Task Ledger_is_newest_first_pages_correctly_and_filters_by_product()
    {
        var products = await SeedAsync(_database.Contoso, productCount: 3);

        await using var dbContext = _database.CreateDbContext(_database.Contoso);
        var repository = new StockMovementRepository(dbContext);

        var firstPage = await repository.ListAsync(new PageRequest(1, 4), Ct);
        var lastPage = await repository.ListAsync(new PageRequest(2, 4), Ct);
        var oneProduct = await repository.ListForProductAsync(products[0].Id, new PageRequest(), Ct);

        Assert.Equal((6, 2, 4, 2), (firstPage.TotalCount, firstPage.TotalPages, firstPage.Items.Count, lastPage.Items.Count));
        Assert.Equal(
            [.. firstPage.Items, .. lastPage.Items],
            [.. firstPage.Items.Concat(lastPage.Items).OrderByDescending(movement => movement.OccurredAt)]);
        Assert.All(oneProduct.Items, movement => Assert.Equal(products[0].Id, movement.ProductId));
        Assert.Equal(2, oneProduct.TotalCount);
    }

    [Fact]
    public async Task Ledger_only_contains_the_current_tenants_movements()
    {
        await SeedAsync(_database.Contoso, productCount: 2);

        await using var dbContext = _database.CreateDbContext(_database.Fabrikam);
        var page = await new StockMovementRepository(dbContext).ListAsync(new PageRequest(), Ct);

        Assert.Empty(page.Items);
    }

    /// <summary>Each product gets a receipt of 5 and a shipment of 2, at increasing times.</summary>
    private async Task<IReadOnlyList<Product>> SeedAsync(Tenant tenant, int productCount)
    {
        await using var dbContext = _database.CreateDbContext(tenant);
        var products = new List<Product>();

        for (var i = 0; i < productCount; i++)
        {
            var product = Product.Create(tenant.Id, $"SKU-{i:D3}", $"Product {i}");
            product.ReceiveStock(5, Start.AddMinutes(i * 2));
            product.ShipStock(2, Start.AddMinutes(i * 2 + 1));

            // Only the product is added: its new movements are saved with it, through Product.Movements.
            dbContext.Products.Add(product);
            products.Add(product);
        }

        await dbContext.SaveChangesAsync(Ct);
        return products;
    }
}
