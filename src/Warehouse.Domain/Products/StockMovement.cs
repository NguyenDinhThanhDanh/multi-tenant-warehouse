using Warehouse.Domain.Common;
using Warehouse.Domain.Tenants;

namespace Warehouse.Domain.Products;

/// <summary>
/// One line of the stock ledger: goods received or shipped for a product.
/// Only <see cref="Product"/> creates movements, so the ledger always matches the quantity on hand.
/// </summary>
public sealed class StockMovement : Entity<Guid>, ITenantOwned
{
    private StockMovement() { } // Used by EF Core.

    internal StockMovement(Product product, StockMovementType type, int quantity, DateTime occurredAtUtc)
    {
        if (occurredAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The time of a stock movement must be in UTC.", nameof(occurredAtUtc));
        }

        Id = Guid.CreateVersion7();
        TenantId = product.TenantId;
        ProductId = product.Id;
        Product = product;
        Type = type;
        Quantity = quantity;
        QuantityAfter = product.QuantityOnHand;
        OccurredAtUtc = occurredAtUtc;
    }

    public TenantId TenantId { get; private init; }

    public Guid ProductId { get; private init; }

    /// <summary>Navigation used by queries (for example to project the SKU). Not loaded by default.</summary>
    public Product Product { get; private init; } = null!;

    public StockMovementType Type { get; private init; }

    /// <summary>Number of units moved. Always positive; <see cref="Type"/> gives the direction.</summary>
    public int Quantity { get; private init; }

    /// <summary>Quantity on hand right after this movement, so the ledger reads like a bank statement.</summary>
    public int QuantityAfter { get; private init; }

    public DateTime OccurredAtUtc { get; private init; }
}
