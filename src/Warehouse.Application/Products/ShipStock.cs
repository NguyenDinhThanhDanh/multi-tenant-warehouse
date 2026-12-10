using Warehouse.Application.Common;
using Warehouse.Application.StockMovements;
using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

/// <summary>Goods leave the warehouse and are removed from the product's stock.</summary>
public sealed record ShipStockCommand(Guid ProductId, int Quantity);

public sealed class ShipStockHandler(
    IProductRepository products,
    IStockMovementRepository movements,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<ProductResponse> HandleAsync(
        ShipStockCommand command,
        CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(command.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), command.ProductId);

        var movement = product.ShipStock(command.Quantity, clock.GetUtcNow().UtcDateTime);
        movements.Add(movement);

        // Stock change and ledger entry are saved in one transaction.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductResponse.From(product);
    }
}
