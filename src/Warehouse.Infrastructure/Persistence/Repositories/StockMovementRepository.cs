using Warehouse.Application.Common;
using Warehouse.Application.StockMovements;
using Warehouse.Domain.Products;
using Warehouse.Infrastructure.Persistence.Queries;

namespace Warehouse.Infrastructure.Persistence.Repositories;

internal sealed class StockMovementRepository(WarehouseDbContext dbContext) : IStockMovementRepository
{
    public void Add(StockMovement movement) => dbContext.StockMovements.Add(movement);

    public Task<PagedResult<StockMovementResponse>> ListAsync(
        Guid? productId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var movements = dbContext.StockMovements.AsQueryable();

        if (productId is { } id)
        {
            movements = movements.Where(movement => movement.ProductId == id);
        }

        // No N+1: reading movement.Product inside Select becomes a SQL JOIN, so each page is ONE query.
        // Loading movements first and then each product separately would cost 1 + N queries.
        return movements
            .OrderByDescending(movement => movement.OccurredAtUtc)
            .ThenByDescending(movement => movement.Id) // Unique tie-breaker keeps pages stable.
            .Select(movement => new StockMovementResponse(
                movement.Id,
                movement.ProductId,
                movement.Product.Sku,
                movement.Product.Name,
                movement.Type,
                movement.Quantity,
                movement.QuantityAfter,
                movement.OccurredAtUtc))
            .ToPagedResultAsync(page, cancellationToken);
    }
}
