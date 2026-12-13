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
    public async Task<ProductResponse> HandleAsync(
        ShipStockCommand command,
        CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(command.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), command.ProductId);

        product.ShipStock(command.Quantity, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductResponse.From(product);
    }
}
