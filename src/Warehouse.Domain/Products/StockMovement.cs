using Warehouse.Domain.Common;
using Warehouse.Domain.Tenants;

namespace Warehouse.Domain.Products;

public sealed class StockMovement : Entity<Guid>, ITenantOwned
{
    private StockMovement() { } // Used by EF Core.

    internal static StockMovement Create(
        Product product,
        MovementType type,
        int quantity,
        int quantityAfter,
        DateTimeOffset occurredAtUtc)
    {
        Guard.Positive(quantity, nameof(Quantity));
        if (quantityAfter < 0)
        {
            throw new InvalidOperationException("Stock cannot be negative.");
        }

        return new StockMovement
        {
            Id = Guid.CreateVersion7(),
            TenantId = product.TenantId,
            ProductId = product.Id,
            Product = product,
            Type = type,
            Quantity = quantity,
            QuantityAfter = quantityAfter,
            OccurredAt = occurredAtUtc.ToUniversalTime(),
        };
    }

    public TenantId TenantId { get; private init; }

    public Guid ProductId { get; private init; }

    public Product Product { get; private init; } = null!;

    public MovementType Type { get; private init; }

    public int Quantity { get; private init; }

    public int QuantityAfter { get; private init; }

    public DateTimeOffset OccurredAt { get; private init; }
}
