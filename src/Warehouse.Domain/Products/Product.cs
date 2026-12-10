using Warehouse.Domain.Common;
using Warehouse.Domain.Tenants;

namespace Warehouse.Domain.Products;

/// <summary>
/// A stock-keeping unit a tenant stores in the warehouse, with the quantity currently on hand.
/// </summary>
public sealed class Product : Entity<Guid>, ITenantOwned
{
    public const int SkuMaxLength = 64;
    public const int NameMaxLength = 200;

    private Product() { } // Used by EF Core.

    public TenantId TenantId { get; private init; }

    /// <summary>Stock-keeping unit code, unique per tenant. Stored in upper case.</summary>
    public string Sku { get; private init; } = null!;

    public string Name { get; private set; } = null!;

    public int QuantityOnHand { get; private set; }

    public static Product Create(TenantId tenantId, string sku, string name) => new()
    {
        Id = Guid.CreateVersion7(),
        TenantId = tenantId,
        Sku = Guard.NotEmpty(sku, SkuMaxLength, nameof(Sku)).ToUpperInvariant(),
        Name = Guard.NotEmpty(name, NameMaxLength, nameof(Name)),
    };

    /// <returns>The ledger entry for this receipt, to be saved with the product.</returns>
    public StockMovement ReceiveStock(int quantity, DateTime occurredAtUtc)
    {
        QuantityOnHand += Guard.Positive(quantity, "Quantity");
        return new StockMovement(this, StockMovementType.Receipt, quantity, occurredAtUtc);
    }

    /// <returns>The ledger entry for this shipment, to be saved with the product.</returns>
    public StockMovement ShipStock(int quantity, DateTime occurredAtUtc)
    {
        Guard.Positive(quantity, "Quantity");

        if (quantity > QuantityOnHand)
        {
            throw new DomainException(
                $"Cannot ship {quantity} unit(s) of '{Sku}': only {QuantityOnHand} on hand.");
        }

        QuantityOnHand -= quantity;
        return new StockMovement(this, StockMovementType.Shipment, quantity, occurredAtUtc);
    }
}
