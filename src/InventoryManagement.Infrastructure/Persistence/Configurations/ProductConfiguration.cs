namespace InventoryManagement.Infrastructure.Persistence.Configurations;

using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    [Obsolete]
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Sku)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(p => p.Sku)
            .IsUnique()
            .HasDatabaseName("UQ_Products_Sku");

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.Description)
            .HasMaxLength(1000);

        builder.Property(p => p.ReorderLevel)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(p => p.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(p => p.CreatedUtc)
            .IsRequired()
            .HasColumnType("datetime2(7)");

        builder.Property(p => p.UpdatedUtc)
            .IsRequired()
            .HasColumnType("datetime2(7)");

        builder.Property(p => p.StockRevision)
            .IsRequired()
            .HasDefaultValue(1);

        // RowVersion - SQL Server timestamp for optimistic concurrency
        builder.Property(p => p.RowVersion)
            .IsRowVersion()
            .IsRequired();

        // Navigation
        builder.HasMany(p => p.Movements)
            .WithOne(m => m.Product)
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.NoAction);

        // Check constraint
        builder.HasCheckConstraint("CK_Products_ReorderLevel", "[ReorderLevel] >= 0");
    }
}