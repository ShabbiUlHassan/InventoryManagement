namespace InventoryManagement.Infrastructure.Persistence;

using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    // Helper for concurrency: get original RowVersion for a tracked entity
    public byte[]? GetOriginalRowVersion<TEntity>(TEntity entity) where TEntity : class
    {
        var entry = Entry(entity);
        if (entry.State == EntityState.Unchanged || entry.State == EntityState.Modified)
        {
            var rowVersionProperty = entry.Property("RowVersion");
            if (rowVersionProperty != null)
            {
                return rowVersionProperty.OriginalValue as byte[];
            }
        }
        return null;
    }
}