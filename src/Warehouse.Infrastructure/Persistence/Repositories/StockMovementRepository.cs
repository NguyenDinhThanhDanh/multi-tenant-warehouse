using System.Linq.Expressions;
using Warehouse.Application.Common;
using Warehouse.Application.Products;
using Warehouse.Domain.Products;
using Warehouse.Infrastructure.Persistence.Queries;

namespace Warehouse.Infrastructure.Persistence.Repositories;

internal sealed class StockMovementRepository(WarehouseDbContext dbContext) : IStockMovementRepository
{
    // No N+1: reading movement.Product inside the projection becomes a SQL JOIN, so each page is ONE query.
    // Loading movements first and then each product separately would cost 1 + N queries.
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
        ToPage(dbContext.StockMovements.Where(movement => movement.ProductId == productId), page, cancellationToken);

    public Task<PagedResult<StockMovementResponse>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default) =>
        ToPage(dbContext.StockMovements, page, cancellationToken);

    private static Task<PagedResult<StockMovementResponse>> ToPage(
        IQueryable<StockMovement> movements,
        PageRequest page,
        CancellationToken cancellationToken) =>
        movements
            .OrderByDescending(movement => movement.OccurredAt)
            .ThenByDescending(movement => movement.Id) // Unique tie-breaker keeps pages stable.
            .Select(ToResponse)
            .ToPagedResultAsync(page, cancellationToken);
}
