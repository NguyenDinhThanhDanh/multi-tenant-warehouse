using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;

namespace Warehouse.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", table => table.HasCheckConstraint(
            "CK_Products_QuantityOnHand_NonNegative", "\"QuantityOnHand\" >= 0"));

        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever();

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(product => product.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(product => product.Sku).HasMaxLength(Product.SkuMaxLength);
        builder.Property(product => product.Name).HasMaxLength(Product.NameMaxLength);

        // Optimistic concurrency: every UPDATE ends with "AND Version = <version when loaded>".
        // If another request saved first, no row matches and EF Core throws instead of overwriting.
        builder.Property(product => product.Version).IsConcurrencyToken();
        builder.Navigation(product => product.Movements).HasField("_movements");

        // SKUs are unique per tenant, not globally: two companies may both stock "ABC-1".
        builder.HasIndex(product => new { product.TenantId, product.Sku }).IsUnique();
    }
}
