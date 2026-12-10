using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Warehouse.Domain.Tenants;

namespace Warehouse.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");

        builder.HasKey(tenant => tenant.Id);
        builder.Property(tenant => tenant.Id).ValueGeneratedNever();

        builder.Property(tenant => tenant.Identifier).HasMaxLength(Tenant.IdentifierMaxLength);
        builder.HasIndex(tenant => tenant.Identifier).IsUnique();

        builder.Property(tenant => tenant.Name).HasMaxLength(Tenant.NameMaxLength);
    }
}
