using Warehouse.Application.Common;

namespace Warehouse.Application.Products;

public sealed record ListProductsQuery(int Page = 1, int PageSize = ListProductsQuery.DefaultPageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class ListProductsHandler(IProductRepository products)
{
    public async Task<PagedResult<ProductResponse>> HandleAsync(
        ListProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, ListProductsQuery.MaxPageSize);

        var items = await products.ListAsync((page - 1) * pageSize, pageSize, cancellationToken);
        var totalCount = await products.CountAsync(cancellationToken);

        return new PagedResult<ProductResponse>(
            [.. items.Select(ProductResponse.From)], page, pageSize, totalCount);
    }
}
