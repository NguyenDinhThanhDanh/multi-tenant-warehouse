using Warehouse.Application.Common;
using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

public sealed record ListStockMovementsQuery(Guid ProductId, PageRequest Page);

public sealed class ListStockMovementsHandler(
    IProductRepository products,
    IStockMovementRepository movements)
{
    public async Task<PagedResult<StockMovementResponse>> HandleAsync(
        ListStockMovementsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!await products.ExistsAsync(query.ProductId, cancellationToken))
        {
            throw new NotFoundException(nameof(Product), query.ProductId);
        }

        return await movements.ListForProductAsync(query.ProductId, query.Page, cancellationToken);
    }
}
