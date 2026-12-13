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
    public async Task<ProductResponse> HandleAsync(
        ReceiveStockCommand command,
        CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(command.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), command.ProductId);

        product.ReceiveStock(command.Quantity, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductResponse.From(product);
    }
}
