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

    private readonly List<StockMovement> _movements = [];

    private Product() { } // Used by EF Core.

    public TenantId TenantId { get; private init; }

    /// <summary>Stock-keeping unit code, unique per tenant. Stored in upper case.</summary>
    public string Sku { get; private init; } = null!;

    public string Name { get; private set; } = null!;

    public int QuantityOnHand { get; private set; }

    /// <summary>
    /// Goes up by one on every stock change. The database only accepts a save if the row still has the version
    /// this product was loaded with, so two requests that read the same stock cannot both write it.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>
    /// Movements added to this product in the current request.
    /// This collection is not a complete history; it is not loaded by the repository.
    /// </summary>
    public IReadOnlyCollection<StockMovement> Movements => _movements;

    public static Product Create(TenantId tenantId, string sku, string name) => new()
    {
        Id = Guid.CreateVersion7(),
        TenantId = tenantId,
        Sku = Guard.NotEmpty(sku, SkuMaxLength, nameof(Sku)).ToUpperInvariant(),
        Name = Guard.NotEmpty(name, NameMaxLength, nameof(Name)),
    };

    public void ReceiveStock(int quantity, DateTimeOffset occurredAtUtc)
    {
        var acceptedQuantity = Guard.Positive(quantity, "Quantity");
        QuantityOnHand += acceptedQuantity;
        Version++;
        _movements.Add(StockMovement.Create(
            this,
            MovementType.Receipt,
            acceptedQuantity,
            QuantityOnHand,
            occurredAtUtc));
    }

    public void ShipStock(int quantity, DateTimeOffset occurredAtUtc)
    {
        var acceptedQuantity = Guard.Positive(quantity, "Quantity");

        if (acceptedQuantity > QuantityOnHand)
        {
            throw new DomainException(
                $"Cannot ship {acceptedQuantity} unit(s) of '{Sku}': only {QuantityOnHand} on hand.");
        }

        QuantityOnHand -= acceptedQuantity;
        Version++;
        _movements.Add(StockMovement.Create(
            this,
            MovementType.Shipment,
            acceptedQuantity,
            QuantityOnHand,
            occurredAtUtc));
    }
}
