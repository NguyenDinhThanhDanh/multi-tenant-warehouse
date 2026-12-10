using Warehouse.Domain.Common;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;

namespace Warehouse.Domain.Tests.Products;

public sealed class ProductTests
{
    private static readonly TenantId Tenant = TenantId.New();
    private static readonly DateTime Now = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_normalizes_sku_and_starts_with_empty_stock()
    {
        var product = Product.Create(Tenant, "  box-small ", " Small box ");

        Assert.Equal("BOX-SMALL", product.Sku);
        Assert.Equal("Small box", product.Name);
        Assert.Equal(Tenant, product.TenantId);
        Assert.Equal(0, product.QuantityOnHand);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_an_empty_sku(string sku) =>
        Assert.Throws<DomainException>(() => Product.Create(Tenant, sku, "Small box"));

    [Fact]
    public void Every_stock_change_produces_a_matching_ledger_entry()
    {
        var product = Product.Create(Tenant, "BOX", "Box");

        var receipt = product.ReceiveStock(10, Now);
        var shipment = product.ShipStock(4, Now.AddMinutes(5));

        Assert.Equal(6, product.QuantityOnHand);

        Assert.Equal((StockMovementType.Receipt, 10, 10), (receipt.Type, receipt.Quantity, receipt.QuantityAfter));
        Assert.Equal((StockMovementType.Shipment, 4, 6), (shipment.Type, shipment.Quantity, shipment.QuantityAfter));
        Assert.All([receipt, shipment], movement =>
        {
            Assert.Equal(product.Id, movement.ProductId);
            Assert.Equal(Tenant, movement.TenantId);
        });
    }

    [Fact]
    public void Shipping_more_than_on_hand_is_rejected_and_leaves_stock_unchanged()
    {
        var product = Product.Create(Tenant, "BOX", "Box");
        product.ReceiveStock(3, Now);

        Assert.Throws<DomainException>(() => product.ShipStock(4, Now));
        Assert.Equal(3, product.QuantityOnHand);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Stock_movements_require_a_positive_quantity(int quantity)
    {
        var product = Product.Create(Tenant, "BOX", "Box");

        Assert.Throws<DomainException>(() => product.ReceiveStock(quantity, Now));
        Assert.Throws<DomainException>(() => product.ShipStock(quantity, Now));
    }

    [Fact]
    public void Movement_times_must_be_utc()
    {
        var product = Product.Create(Tenant, "BOX", "Box");

        Assert.Throws<ArgumentException>(() => product.ReceiveStock(1, DateTime.Now));
    }
}
