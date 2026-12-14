using Warehouse.Application.Common;

namespace Warehouse.Application.Products;

/// <summary>The current tenant's whole stock ledger, all products, newest first.</summary>
public sealed record ListAllStockMovementsQuery(PageRequest Page);

public sealed class ListAllStockMovementsHandler(IStockMovementRepository movements)
{
    public Task<PagedResult<StockMovementResponse>> HandleAsync(
        ListAllStockMovementsQuery query,
        CancellationToken cancellationToken = default) =>
        movements.ListAsync(query.Page, cancellationToken);
}
