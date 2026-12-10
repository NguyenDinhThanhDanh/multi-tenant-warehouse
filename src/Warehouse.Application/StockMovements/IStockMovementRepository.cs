using Warehouse.Application.Common;
using Warehouse.Domain.Products;

namespace Warehouse.Application.StockMovements;

/// <summary>Persistence for the stock ledger, scoped to the current tenant.</summary>
public interface IStockMovementRepository
{
    void Add(StockMovement movement);

    /// <summary>Newest first. Optionally only the movements of one product.</summary>
    Task<PagedResult<StockMovementResponse>> ListAsync(
        Guid? productId,
        PageRequest page,
        CancellationToken cancellationToken = default);
}
