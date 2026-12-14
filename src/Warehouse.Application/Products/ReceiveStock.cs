using Warehouse.Application.Common;
using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

/// <summary>Goods arrive at the warehouse and are added to the product's stock.</summary>
public sealed record ReceiveStockCommand(Guid ProductId, int Quantity);

public sealed class ReceiveStockHandler(
    IProductRepository products,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <remarks>If another request changed the stock first, the whole attempt runs again on fresh data.</remarks>
    public Task<ProductResponse> HandleAsync(
        ReceiveStockCommand command,
        CancellationToken cancellationToken = default) =>
        ConcurrencyRetry.ExecuteAsync(
            unitOfWork,
            async ct =>
            {
                var product = await products.GetByIdAsync(command.ProductId, ct)
                    ?? throw new NotFoundException(nameof(Product), command.ProductId);

                product.ReceiveStock(command.Quantity, clock.GetUtcNow());
                return ProductResponse.From(product);
            },
            cancellationToken);
}
