using Microsoft.EntityFrameworkCore;
using Warehouse.Application.Products;
using Warehouse.Domain.Products;

namespace Warehouse.Infrastructure.Persistence.Repositories;

internal sealed class ProductRepository(WarehouseDbContext dbContext) : IProductRepository
{
    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Products.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default) =>
        dbContext.Products.AnyAsync(product => product.Sku == sku, cancellationToken);

    public async Task<IReadOnlyList<Product>> ListAsync(
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await dbContext.Products
            .AsNoTracking()
            .OrderBy(product => product.Sku)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        dbContext.Products.CountAsync(cancellationToken);

    public void Add(Product product) => dbContext.Products.Add(product);
}
