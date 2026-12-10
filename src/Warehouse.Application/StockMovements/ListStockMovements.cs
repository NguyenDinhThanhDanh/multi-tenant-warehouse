using Warehouse.Application.Common;

namespace Warehouse.Application.StockMovements;

public sealed record ListStockMovementsQuery(Guid? ProductId, PageRequest Page);

public sealed class ListStockMovementsHandler(IStockMovementRepository movements)
{
    public Task<PagedResult<StockMovementResponse>> HandleAsync(
        ListStockMovementsQuery query,
        CancellationToken cancellationToken = default) =>
        movements.ListAsync(query.ProductId, query.Page, cancellationToken);
}
