using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Warehouse.Domain.Products;

namespace Warehouse.Infrastructure.Persistence.Configurations;

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements", table => table.HasCheckConstraint(
            "CK_StockMovements_Quantity_Positive", "\"Quantity\" > 0"));

        builder.HasKey(movement => movement.Id);
        builder.Property(movement => movement.Id).ValueGeneratedNever();

        builder.HasOne(movement => movement.Product)
            .WithMany(product => product.Movements)
            .HasForeignKey(movement => movement.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Stored as text ("Receipt"/"Shipment") so the table is readable without the code.
        builder.Property(movement => movement.Type)
            .HasConversion<string>()
            .HasMaxLength(16);

        // Serves one product's ledger: GET /api/products/{id}/movements.
        builder.HasIndex(movement => new
        {
            movement.TenantId,
            movement.ProductId,
            movement.OccurredAt,
        });

        // Serves the whole tenant's ledger, newest first: GET /api/stock-movements.
        builder.HasIndex(movement => new { movement.TenantId, movement.OccurredAt });
    }
}
