using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

/// <summary>
/// Persistence for products. Every method is already scoped to the current tenant,
/// which is why none of them takes a tenant id.
/// </summary>
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Product>> ListAsync(int skip, int take, CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);

    void Add(Product product);
}
