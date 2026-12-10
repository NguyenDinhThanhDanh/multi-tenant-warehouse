using Warehouse.Application.Common;

namespace Warehouse.Application.Products;

public sealed record ListProductsQuery(PageRequest Page);

public sealed class ListProductsHandler(IProductRepository products)
{
    public Task<PagedResult<ProductResponse>> HandleAsync(
        ListProductsQuery query,
        CancellationToken cancellationToken = default) =>
        products.ListAsync(query.Page, cancellationToken);
}
