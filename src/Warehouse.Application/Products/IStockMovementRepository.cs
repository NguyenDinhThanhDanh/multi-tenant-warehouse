using Warehouse.Application.Common;

namespace Warehouse.Application.Products;

/// <summary>Tenant-scoped stock movement reads, projected directly to response records. Newest first.</summary>
public interface IStockMovementRepository
{
    Task<PagedResult<StockMovementResponse>> ListForProductAsync(
        Guid productId,
        PageRequest page,
        CancellationToken cancellationToken = default);

    /// <summary>The whole ledger of the current tenant, every product.</summary>
    Task<PagedResult<StockMovementResponse>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default);
}
