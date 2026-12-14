using Warehouse.Application.Common;
using Warehouse.Application.Products;
using Warehouse.Application.Tests.Support;
using Warehouse.Domain.Common;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;

namespace Warehouse.Application.Tests.Products;

/// <summary>
/// The handlers lose the race once: their first save is rejected, and the second load sees what the
/// other request saved. They must redo the work on that fresh product.
/// </summary>
public sealed class StockHandlerConcurrencyTests
{
    private static readonly TenantId Tenant = TenantId.New();
    private static readonly DateTimeOffset Then = DateTimeOffset.Parse("2026-12-14T09:00:00Z");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Receive_retries_on_fresh_stock_after_a_conflict()
    {
        var (stale, fresh) = SameProductTwice(staleStock: 5, freshStock: 1); // Someone shipped 4 meanwhile.
        var products = new FakeProductRepository(stale, fresh);
        var unitOfWork = new FakeUnitOfWork(conflictsBeforeSuccess: 1);
        var handler = new ReceiveStockHandler(products, unitOfWork, TimeProvider.System);

        var response = await handler.HandleAsync(new ReceiveStockCommand(fresh.Id, 10), Ct);

        Assert.Equal(11, response.QuantityOnHand); // 1 + 10, not the stale 5 + 10.
        Assert.Equal((2, 2), (products.Loads, unitOfWork.SaveCalls));
    }

    [Fact]
    public async Task Ship_retries_on_fresh_stock_after_a_conflict()
    {
        var (stale, fresh) = SameProductTwice(staleStock: 5, freshStock: 7); // Someone received 2 meanwhile.
        var products = new FakeProductRepository(stale, fresh);
        var unitOfWork = new FakeUnitOfWork(conflictsBeforeSuccess: 1);
        var handler = new ShipStockHandler(products, unitOfWork, TimeProvider.System);

        var response = await handler.HandleAsync(new ShipStockCommand(fresh.Id, 4), Ct);

        Assert.Equal(3, response.QuantityOnHand); // 7 - 4.
        Assert.Equal((2, 2), (products.Loads, unitOfWork.SaveCalls));
    }

    [Fact]
    public async Task Ship_fails_with_not_enough_stock_when_the_fresh_stock_no_longer_covers_it()
    {
        // The story: two shipments of 4 on a stock of 5. The other one won, so only 1 is left.
        var (stale, fresh) = SameProductTwice(staleStock: 5, freshStock: 1);
        var products = new FakeProductRepository(stale, fresh);
        var unitOfWork = new FakeUnitOfWork(conflictsBeforeSuccess: 1);
        var handler = new ShipStockHandler(products, unitOfWork, TimeProvider.System);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.HandleAsync(new ShipStockCommand(fresh.Id, 4), Ct));

        Assert.Equal(1, fresh.QuantityOnHand); // Untouched.
        Assert.Equal((2, 1), (products.Loads, unitOfWork.SaveCalls)); // Reloaded, then refused before saving.
    }

    [Fact]
    public async Task Unknown_product_is_not_found_and_not_retried()
    {
        var products = new FakeProductRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new ShipStockHandler(products, unitOfWork, TimeProvider.System);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new ShipStockCommand(Guid.NewGuid(), 1), Ct));

        Assert.Equal((1, 0), (products.Loads, unitOfWork.SaveCalls));
    }

    /// <summary>
    /// Two separate objects standing for one product, as two database reads at different moments would give.
    /// (Their ids differ because the domain mints ids itself; the fake repository ignores ids.)
    /// </summary>
    private static (Product Stale, Product Fresh) SameProductTwice(int staleStock, int freshStock)
    {
        var stale = Product.Create(Tenant, "BOX", "Box");
        stale.ReceiveStock(staleStock, Then);

        var fresh = Product.Create(Tenant, "BOX", "Box");
        fresh.ReceiveStock(freshStock, Then);

        return (stale, fresh);
    }
}
