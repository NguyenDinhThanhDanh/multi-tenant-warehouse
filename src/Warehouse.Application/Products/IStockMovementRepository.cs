using Warehouse.Application.Common;

namespace Warehouse.Application.Products;

/// <summary>Tenant-scoped stock movement reads, projected directly to response records.</summary>
public interface IStockMovementRepository
{
    Task<PagedResult<StockMovementResponse>> ListForProductAsync(
        Guid productId,
        PageRequest page,
        CancellationToken cancellationToken = default);
}
