using Warehouse.Application.Common;
using Warehouse.Application.Tenancy;
using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

public sealed record CreateProductCommand(string Sku, string Name);

public sealed class CreateProductHandler(
    IProductRepository products,
    ITenantContext tenant,
    IUnitOfWork unitOfWork)
{
    public async Task<ProductResponse> HandleAsync(
        CreateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        var product = Product.Create(tenant.TenantId, command.Sku, command.Name);

        if (await products.SkuExistsAsync(product.Sku, cancellationToken))
        {
            throw new ConflictException($"A product with SKU '{product.Sku}' already exists.");
        }

        products.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductResponse.From(product);
    }
}
