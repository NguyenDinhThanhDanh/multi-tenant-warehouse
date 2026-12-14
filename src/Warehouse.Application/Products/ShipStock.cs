using Warehouse.Application.Common;
using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

/// <summary>Goods leave the warehouse and are removed from the product's stock.</summary>
public sealed record ShipStockCommand(Guid ProductId, int Quantity);

public sealed class ShipStockHandler(
    IProductRepository products,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <remarks>
    /// If another request changed the stock first, the whole attempt runs again on fresh data.
    /// That includes the "enough stock?" check: a shipment that no longer fits fails with a 422.
    /// </remarks>
    public Task<ProductResponse> HandleAsync(
        ShipStockCommand command,
        CancellationToken cancellationToken = default) =>
        ConcurrencyRetry.ExecuteAsync(
            unitOfWork,
            async ct =>
            {
                var product = await products.GetByIdAsync(command.ProductId, ct)
                    ?? throw new NotFoundException(nameof(Product), command.ProductId);

                product.ShipStock(command.Quantity, clock.GetUtcNow());
                return ProductResponse.From(product);
            },
            cancellationToken);
}
