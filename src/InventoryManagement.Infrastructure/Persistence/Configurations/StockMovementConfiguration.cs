namespace InventoryManagement.Infrastructure.Persistence.Configurations;

using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    [Obsolete]
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.ProductId)
            .IsRequired();

        builder.Property(m => m.Type)
            .IsRequired()
            .HasConversion<byte>();

        builder.Property(m => m.Quantity)
            .IsRequired();

        builder.Property(m => m.Note)
            .HasMaxLength(500);

        builder.Property(m => m.CreatedUtc)
            .IsRequired()
            .HasColumnType("datetime2(7)");

        // RowVersion for optimistic concurrency on movements
        builder.Property(m => m.RowVersion)
            .IsRowVersion()
            .IsRequired();

        // Foreign key
        builder.HasOne(m => m.Product)
            .WithMany(p => p.Movements)
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.NoAction);

        // Indexes
        builder.HasIndex(m => new { m.ProductId, m.CreatedUtc })
            .HasDatabaseName("IX_StockMovements_ProductId_CreatedUtc");

        builder.HasIndex(m => m.CreatedUtc)
            .HasDatabaseName("IX_StockMovements_CreatedUtc");

        // Check constraints
        builder.HasCheckConstraint("CK_StockMovements_Quantity", "[Quantity] > 0");
        builder.HasCheckConstraint("CK_StockMovements_Type", "[Type] IN (1, 2)");
    }
}