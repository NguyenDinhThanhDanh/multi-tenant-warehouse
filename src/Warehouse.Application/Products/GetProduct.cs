using Warehouse.Application.Common;
using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

public sealed record GetProductQuery(Guid ProductId);

public sealed class GetProductHandler(IProductRepository products)
{
    public async Task<ProductResponse> HandleAsync(
        GetProductQuery query,
        CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(query.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), query.ProductId);

        return ProductResponse.From(product);
    }
}
