using Warehouse.Domain.Common;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;

namespace Warehouse.Domain.Tests.Products;

public sealed class ProductTests
{
    private static readonly TenantId Tenant = TenantId.New();
    private static readonly DateTimeOffset OccurredAt = DateTimeOffset.Parse("2026-12-13T21:00:00Z");

    [Fact]
    public void Create_normalizes_sku_and_starts_with_empty_stock()
    {
        var product = Product.Create(Tenant, "  box-small ", " Small box ");

        Assert.Equal("BOX-SMALL", product.Sku);
        Assert.Equal("Small box", product.Name);
        Assert.Equal(Tenant, product.TenantId);
        Assert.Equal(0, product.QuantityOnHand);
    }

    [Fact]
    public void Every_stock_change_bumps_the_version_but_a_refused_one_does_not()
    {
        var product = Product.Create(Tenant, "BOX", "Box");
        Assert.Equal(0, product.Version);

        product.ReceiveStock(5, OccurredAt);
        product.ShipStock(2, OccurredAt);
        Assert.Equal(2, product.Version);

        Assert.Throws<DomainException>(() => product.ShipStock(10, OccurredAt));
        Assert.Equal(2, product.Version);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_an_empty_sku(string sku) =>
        Assert.Throws<DomainException>(() => Product.Create(Tenant, sku, "Small box"));

    [Fact]
    public void Receiving_then_shipping_updates_quantity_on_hand()
    {
        var product = Product.Create(Tenant, "BOX", "Box");

        product.ReceiveStock(10, OccurredAt);
        product.ShipStock(4, OccurredAt);

        Assert.Equal(6, product.QuantityOnHand);
        Assert.Collection(
            product.Movements,
            movement =>
            {
                Assert.Equal(MovementType.Receipt, movement.Type);
                Assert.Equal(10, movement.Quantity);
                Assert.Equal(10, movement.QuantityAfter);
                Assert.Equal(OccurredAt, movement.OccurredAt);
                Assert.Equal(product.TenantId, movement.TenantId);
            },
            movement =>
            {
                Assert.Equal(MovementType.Shipment, movement.Type);
                Assert.Equal(4, movement.Quantity);
                Assert.Equal(6, movement.QuantityAfter);
                Assert.Equal(OccurredAt, movement.OccurredAt);
                Assert.Equal(product.TenantId, movement.TenantId);
            });
    }

    [Fact]
    public void Shipping_more_than_on_hand_is_rejected_and_leaves_stock_unchanged()
    {
        var product = Product.Create(Tenant, "BOX", "Box");
        product.ReceiveStock(3, OccurredAt);

        Assert.Throws<DomainException>(() => product.ShipStock(4, OccurredAt));
        Assert.Equal(3, product.QuantityOnHand);
        Assert.Single(product.Movements);
    }

    [Fact]
    public void Movement_occurrence_is_normalized_to_utc()
    {
        var product = Product.Create(Tenant, "BOX", "Box");
        var occurredAt = new DateTimeOffset(2026, 12, 13, 22, 0, 0, TimeSpan.FromHours(1));

        product.ReceiveStock(1, occurredAt);

        var movement = Assert.Single(product.Movements);
        Assert.Equal(TimeSpan.Zero, movement.OccurredAt.Offset);
        Assert.Equal(occurredAt, movement.OccurredAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Stock_movements_require_a_positive_quantity(int quantity)
    {
        var product = Product.Create(Tenant, "BOX", "Box");

        Assert.Throws<DomainException>(() => product.ReceiveStock(quantity, OccurredAt));
        Assert.Throws<DomainException>(() => product.ShipStock(quantity, OccurredAt));
    }
}
