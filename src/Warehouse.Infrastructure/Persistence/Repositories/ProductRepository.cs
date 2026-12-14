using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Warehouse.Application.Common;
using Warehouse.Application.Products;
using Warehouse.Domain.Products;
using Warehouse.Infrastructure.Persistence.Queries;

namespace Warehouse.Infrastructure.Persistence.Repositories;

internal sealed class ProductRepository(WarehouseDbContext dbContext) : IProductRepository
{
    // Translated to SQL: the database returns only these four columns, and nothing gets tracked.
    private static readonly Expression<Func<Product, ProductResponse>> ToResponse =
        product => new ProductResponse(product.Id, product.Sku, product.Name, product.QuantityOnHand);

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Products.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Products.AnyAsync(product => product.Id == id, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default) =>
        dbContext.Products.AnyAsync(product => product.Sku == sku, cancellationToken);

    public void Add(Product product) => dbContext.Products.Add(product);

    public Task<PagedResult<ProductResponse>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default) =>
        dbContext.Products
            .OrderBy(product => product.Sku) // SKU is unique per tenant, so pages are stable.
            .Select(ToResponse)
            .ToPagedResultAsync(page, cancellationToken);

    public async Task<IReadOnlyList<ProductResponse>> ListLowStockAsync(
        int threshold,
        CancellationToken cancellationToken = default) =>
        await dbContext.Products
            .Where(product => product.QuantityOnHand <= threshold)
            .OrderBy(product => product.QuantityOnHand)
            .ThenBy(product => product.Sku)
            .Select(ToResponse)
            .ToListAsync(cancellationToken);
}
