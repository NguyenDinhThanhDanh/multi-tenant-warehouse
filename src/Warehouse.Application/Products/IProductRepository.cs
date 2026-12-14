using Warehouse.Application.Common;
using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

/// <summary>
/// Persistence for products. Every method is already scoped to the current tenant,
/// which is why none of them takes a tenant id.
/// Writes load entities; reads project straight to response DTOs (only the needed columns, no tracking).
/// </summary>
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default);

    void Add(Product product);

    Task<PagedResult<ProductResponse>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Products with a quantity on hand at or below <paramref name="threshold"/>, lowest first.</summary>
    Task<IReadOnlyList<ProductResponse>> ListLowStockAsync(int threshold, CancellationToken cancellationToken = default);
}
