using System.Linq.Expressions;
using Warehouse.Application.Common;
using Warehouse.Application.Products;
using Warehouse.Domain.Products;
using Warehouse.Infrastructure.Persistence.Queries;

namespace Warehouse.Infrastructure.Persistence.Repositories;

internal sealed class StockMovementRepository(WarehouseDbContext dbContext) : IStockMovementRepository
{
    private static readonly Expression<Func<StockMovement, StockMovementResponse>> ToResponse =
        movement => new StockMovementResponse(
            movement.Id,
            movement.ProductId,
            movement.Product.Sku,
            movement.Product.Name,
            movement.Type,
            movement.Quantity,
            movement.QuantityAfter,
            movement.OccurredAt);

    public Task<PagedResult<StockMovementResponse>> ListForProductAsync(
        Guid productId,
        PageRequest page,
        CancellationToken cancellationToken = default) =>
        dbContext.StockMovements
            .Where(movement => movement.ProductId == productId)
            .OrderByDescending(movement => movement.OccurredAt)
            .ThenByDescending(movement => movement.Id)
            .Select(ToResponse)
            .ToPagedResultAsync(page, cancellationToken);
}
