using Warehouse.Application.Common;
using Warehouse.Application.Products;
using Warehouse.Domain.Products;

namespace Warehouse.Application.Tests.Support;

/// <summary>
/// Hands out a fresh copy of the product on every load, the way a database read after a conflict would:
/// the first load sees the first version, the next load the second, and so on.
/// </summary>
internal sealed class FakeProductRepository(params Product[] versionsInLoadOrder) : IProductRepository
{
    private readonly Queue<Product> _versions = new(versionsInLoadOrder);

    public int Loads { get; private set; }

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Loads++;
        return Task.FromResult(_versions.Count > 0 ? _versions.Dequeue() : null);
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public void Add(Product product) => throw new NotSupportedException();

    public Task<PagedResult<ProductResponse>> ListAsync(PageRequest page, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<ProductResponse>> ListLowStockAsync(
        int threshold,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
