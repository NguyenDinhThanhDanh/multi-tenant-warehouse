using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

public sealed record ProductResponse(Guid Id, string Sku, string Name, int QuantityOnHand)
{
    public static ProductResponse From(Product product) =>
        new(product.Id, product.Sku, product.Name, product.QuantityOnHand);
}
