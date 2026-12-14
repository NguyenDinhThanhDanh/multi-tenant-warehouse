using Microsoft.EntityFrameworkCore;
using Warehouse.Application.Common;
using Warehouse.Domain.Products;
using Warehouse.Infrastructure.Tests.Support;

namespace Warehouse.Infrastructure.Tests.Persistence;

/// <summary>
/// Two requests read the same stock at the same moment. Only the first save may win;
/// the second must be rejected instead of silently overwriting it (a "lost update").
/// </summary>
public sealed class ConcurrencyTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-14T09:00:00Z");
    private readonly SqliteTestDatabase _database = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await _database.InitializeAsync(Ct);

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task Second_of_two_simultaneous_shipments_is_rejected_and_nothing_of_it_is_saved()
    {
        var productId = await AddProductWithStockAsync(quantity: 5);

        // Both requests load the product while it still has 5 on hand.
        await using var first = _database.CreateDbContext(_database.Contoso);
        await using var second = _database.CreateDbContext(_database.Contoso);
        var firstCopy = await first.Products.SingleAsync(p => p.Id == productId, Ct);
        var secondCopy = await second.Products.SingleAsync(p => p.Id == productId, Ct);

        // Both pass the "enough stock?" check, because each one saw 5.
        firstCopy.ShipStock(4, Now);
        secondCopy.ShipStock(4, Now);

        await first.SaveChangesAsync(Ct);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => second.SaveChangesAsync(Ct));

        // The loser forgot its stale copy, so the same context can reload fresh data and retry.
        Assert.Empty(second.ChangeTracker.Entries());
        var reloaded = await second.Products.SingleAsync(p => p.Id == productId, Ct);
        Assert.NotSame(secondCopy, reloaded); // Without Clear(), EF would hand back the stale tracked instance.
        Assert.Equal(1, reloaded.QuantityOnHand);

        // The database holds the first shipment only: 5 - 4 = 1, and one shipment in the ledger.
        await using var check = _database.CreateDbContext(_database.Contoso);
        var product = await check.Products.SingleAsync(p => p.Id == productId, Ct);
        var shipments = await check.StockMovements
            .CountAsync(m => m.ProductId == productId && m.Type == MovementType.Shipment, Ct);

        Assert.Equal(1, product.QuantityOnHand);
        Assert.Equal(1, shipments);
    }

    private async Task<Guid> AddProductWithStockAsync(int quantity)
    {
        await using var dbContext = _database.CreateDbContext(_database.Contoso);
        var product = Product.Create(_database.Contoso.Id, "BOX", "Box");
        product.ReceiveStock(quantity, Now);
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(Ct);
        return product.Id;
    }
}
