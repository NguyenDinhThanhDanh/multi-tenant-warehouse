namespace Warehouse.Application.Products;

/// <summary>
/// Finds products that need restocking. Used by a background job, which shows that a use case
/// doesn't care whether an HTTP request or a timer triggers it.
/// </summary>
public sealed record GetLowStockProductsQuery(int Threshold);

public sealed class GetLowStockProductsHandler(IProductRepository products)
{
    public Task<IReadOnlyList<ProductResponse>> HandleAsync(
        GetLowStockProductsQuery query,
        CancellationToken cancellationToken = default) =>
        products.ListLowStockAsync(query.Threshold, cancellationToken);
}
