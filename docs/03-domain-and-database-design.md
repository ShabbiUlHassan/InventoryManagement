# 03 - Domain and Database Design

## Inventory Management System

**Document Version:** 1.0  
**Date:** 2026-12-09  
**Status:** Phase 1 - Domain & Database Design  

---

## 1. Domain Model Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                         Product                                  │
├─────────────────────────────────────────────────────────────────┤
│  Id: int (PK)                                                   │
│  SKU: string (Unique, Required, Max 50)                         │
│  Name: string (Required, Max 200)                               │
│  Description: string? (Max 1000)                                │
│  ReorderLevel: int (Default 0, >= 0)                            │
│  IsActive: bool (Default true)                                  │
│  CreatedUtc: DateTime (UTC)                                     │
│  UpdatedUtc: DateTime (UTC)                                     │
│  StockRevision: int (Application-managed, starts at 1)          │
│  RowVersion: byte[] (SQL Server timestamp, concurrency token)   │
│                                                                 │
│  Methods:                                                       │
│  - Deactivate()                                                 │
│  - IncrementStockRevision()                                     │
│  - UpdateDetails(name, description, reorderLevel)               │
└─────────────────────────────────────────────────────────────────┘
                              │
                              │ 1:* (ProductId FK)
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                       StockMovement                              │
├─────────────────────────────────────────────────────────────────┤
│  Id: int (PK)                                                   │
│  ProductId: int (FK, Required)                                  │
│  Type: MovementType (In / Out)                                  │
│  Quantity: int (> 0)                                            │
│  Note: string? (Max 500)                                        │
│  CreatedUtc: DateTime (UTC)                                     │
│  RowVersion: byte[] (SQL Server timestamp, concurrency token)   │
│                                                                 │
│  Factory Method:                                                │
│  - Create(productId, type, quantity, note)                      │
└─────────────────────────────────────────────────────────────────┘
```

---

## 2. Domain Entities

### 2.1 MovementType Enum

```csharp
// InventoryManagement.Domain/Enums/MovementType.cs
namespace InventoryManagement.Domain.Enums;

public enum MovementType : byte
{
    In = 1,
    Out = 2
}
```

**Design Notes:**
- `byte` underlying type for storage efficiency
- Explicit values (1, 2) for stable database representation
- No `Unknown` or `None` - invalid by design

---

### 2.2 Product Entity

```csharp
// InventoryManagement.Domain/Entities/Product.cs
namespace InventoryManagement.Domain.Entities;

using InventoryManagement.Domain.Enums;
using InventoryManagement.Domain.Exceptions;

public sealed class Product
{
    private Product() { } // EF Core

    public Product(string sku, string name, string? description, int reorderLevel)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU is required", nameof(sku));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required", nameof(name));
        if (reorderLevel < 0)
            throw new ArgumentException("Reorder level cannot be negative", nameof(reorderLevel));

        Sku = NormalizeSku(sku);
        Name = name.Trim();
        Description = description?.Trim();
        ReorderLevel = reorderLevel;
        IsActive = true;
        CreatedUtc = DateTime.UtcNow;
        UpdatedUtc = DateTime.UtcNow;
        StockRevision = 1;
    }

    // Properties
    public int Id { get; private set; }
    public string Sku { get; private set; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public int ReorderLevel { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedUtc { get; private set; }
    public DateTime UpdatedUtc { get; private set; }
    public int StockRevision { get; private set; }
    public byte[]? RowVersion { get; private set; }

    // Navigation (EF Core)
    private readonly List<StockMovement> _movements = [];
    public IReadOnlyCollection<StockMovement> Movements => _movements.AsReadOnly();

    // Domain Methods
    public void UpdateDetails(string name, string? description, int reorderLevel)
    {
        if (!IsActive)
            throw new InvalidOperationException("Cannot update a deactivated product");
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required", nameof(name));
        if (reorderLevel < 0)
            throw new ArgumentException("Reorder level cannot be negative", nameof(reorderLevel));

        Name = name.Trim();
        Description = description?.Trim();
        ReorderLevel = reorderLevel;
        UpdatedUtc = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new InvalidOperationException("Product is already deactivated");
        IsActive = false;
        UpdatedUtc = DateTime.UtcNow;
    }

    public void IncrementStockRevision()
    {
        StockRevision++;
        UpdatedUtc = DateTime.UtcNow;
    }

    public bool IsBelowReorderLevel(int currentStock) => currentStock <= ReorderLevel;

    private static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();

    // Equality by SKU for duplicate detection
    public bool SkuEquals(string otherSku) => 
        Sku.Equals(NormalizeSku(otherSku), StringComparison.OrdinalIgnoreCase);
}
```

---

### 2.3 StockMovement Entity

```csharp
// InventoryManagement.Domain/Entities/StockMovement.cs
namespace InventoryManagement.Domain.Entities;

using InventoryManagement.Domain.Enums;

public sealed class StockMovement
{
    private StockMovement() { } // EF Core

    private StockMovement(int productId, MovementType type, int quantity, string? note)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        ProductId = productId;
        Type = type;
        Quantity = quantity;
        Note = note?.Trim();
        CreatedUtc = DateTime.UtcNow;
    }

    // Factory method for consistent creation
    public static StockMovement Create(int productId, MovementType type, int quantity, string? note)
        => new(productId, type, quantity, note);

    // Properties
    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public MovementType Type { get; private set; }
    public int Quantity { get; private set; }
    public string? Note { get; private set; }
    public DateTime CreatedUtc { get; private set; }
    public byte[]? RowVersion { get; private set; }

    // Navigation
    public Product? Product { get; private set; }

    // Business helpers
    public bool IsIn => Type == MovementType.In;
    public bool IsOut => Type == MovementType.Out;
    public int StockDelta => IsIn ? Quantity : -Quantity;
}
```

---

### 2.4 Domain Exceptions

```csharp
// InventoryManagement.Domain/Exceptions/InsufficientStockException.cs
namespace InventoryManagement.Domain.Exceptions;

public sealed class InsufficientStockException : DomainException
{
    public int AvailableStock { get; }
    public int RequestedQuantity { get; }

    public InsufficientStockException(int availableStock, int requestedQuantity)
        : base($"Insufficient stock. Only {availableStock} units available. Requested: {requestedQuantity}.")
    {
        AvailableStock = availableStock;
        RequestedQuantity = requestedQuantity;
    }
}

// InventoryManagement.Domain/Exceptions/DuplicateSkuException.cs
public sealed class DuplicateSkuException : DomainException
{
    public string Sku { get; }

    public DuplicateSkuException(string sku)
        : base($"SKU '{sku}' already exists. Please choose a different SKU.")
    {
        Sku = sku;
    }
}

// InventoryManagement.Domain/Exceptions/ProductNotFoundException.cs
public sealed class ProductNotFoundException : DomainException
{
    public int ProductId { get; }

    public ProductNotFoundException(int productId)
        : base($"Product with ID {productId} was not found.")
    {
        ProductId = productId;
    }
}

// InventoryManagement.Domain/Exceptions/ConcurrencyConflictException.cs
public sealed class ConcurrencyConflictException : DomainException
{
    public int CurrentStock { get; }

    public ConcurrencyConflictException(int currentStock)
        : base($"Another user has updated this product's stock. The latest available stock is {currentStock} units. Please review and try again.")
    {
        CurrentStock = currentStock;
    }
}

// InventoryManagement.Domain/Exceptions/DomainException.cs
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}
```

---

## 3. Database Schema

### 3.1 Products Table

```sql
CREATE TABLE [dbo].[Products] (
    [Id]              INT             IDENTITY(1,1) NOT NULL,
    [Sku]             NVARCHAR(50)    NOT NULL,
    [Name]            NVARCHAR(200)   NOT NULL,
    [Description]     NVARCHAR(1000)  NULL,
    [ReorderLevel]    INT             NOT NULL DEFAULT 0,
    [IsActive]        BIT             NOT NULL DEFAULT 1,
    [CreatedUtc]      DATETIME2(7)    NOT NULL,
    [UpdatedUtc]      DATETIME2(7)    NOT NULL,
    [StockRevision]   INT             NOT NULL DEFAULT 1,
    [RowVersion]      ROWVERSION      NOT NULL,
    CONSTRAINT [PK_Products] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_Products_Sku] UNIQUE NONCLUSTERED ([Sku] ASC),
    CONSTRAINT [CK_Products_ReorderLevel] CHECK ([ReorderLevel] >= 0)
);

CREATE INDEX [IX_Products_IsActive] ON [dbo].[Products] ([IsActive]);
```

### 3.2 StockMovements Table

```sql
CREATE TABLE [dbo].[StockMovements] (
    [Id]              INT             IDENTITY(1,1) NOT NULL,
    [ProductId]       INT             NOT NULL,
    [Type]            TINYINT         NOT NULL,
    [Quantity]        INT             NOT NULL,
    [Note]            NVARCHAR(500)   NULL,
    [CreatedUtc]      DATETIME2(7)    NOT NULL,
    [RowVersion]      ROWVERSION      NOT NULL,
    CONSTRAINT [PK_StockMovements] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_StockMovements_Products] FOREIGN KEY ([ProductId]) 
        REFERENCES [dbo].[Products] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_StockMovements_Quantity] CHECK ([Quantity] > 0),
    CONSTRAINT [CK_StockMovements_Type] CHECK ([Type] IN (1, 2))
);

CREATE INDEX [IX_StockMovements_ProductId_CreatedUtc] 
    ON [dbo].[StockMovements] ([ProductId] ASC, [CreatedUtc] DESC);
CREATE INDEX [IX_StockMovements_CreatedUtc] 
    ON [dbo].[StockMovements] ([CreatedUtc] DESC);
```

### 3.3 Key Design Decisions

| Decision | Rationale |
|----------|-----------|
| `ROWVERSION` on both tables | SQL Server native optimistic concurrency; 8-byte binary |
| `StockRevision` (int) | Application-managed counter incremented on each movement; forces Product row update |
| `ON DELETE NO ACTION` | Prevents deleting product with movements; soft delete only |
| `TINYINT` for MovementType | 1 byte; matches `byte` enum |
| `DATETIME2(7)` | High precision UTC timestamps |
| Composite index on `(ProductId, CreatedUtc DESC)` | Optimizes movement history queries (latest first) |

---

## 4. EF Core Configurations

### 4.1 ProductConfiguration

```csharp
// InventoryManagement.Infrastructure/Persistence/Configurations/ProductConfiguration.cs
namespace InventoryManagement.Infrastructure.Persistence.Configurations;

using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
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
            .OnDelete(DeleteBehavior.NoAction); // Prevent cascade delete

        // Check constraint
        builder.HasCheckConstraint("CK_Products_ReorderLevel", "[ReorderLevel] >= 0");
    }
}
```

---

### 4.2 StockMovementConfiguration

```csharp
// InventoryManagement.Infrastructure/Persistence/Configurations/StockMovementConfiguration.cs
namespace InventoryManagement.Infrastructure.Persistence.Configurations;

using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.ProductId)
            .IsRequired();

        builder.Property(m => m.Type)
            .IsRequired()
            .HasConversion<byte>(); // Store enum as byte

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
```

---

## 5. ApplicationDbContext

```csharp
// InventoryManagement.Infrastructure/Persistence/ApplicationDbContext.cs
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
```

---

### 5.1 DesignTimeDbContextFactory (for EF Core CLI)

```csharp
// InventoryManagement.Infrastructure/Persistence/DesignTimeDbContextFactory.cs
namespace InventoryManagement.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=InventoryManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true";

        optionsBuilder.UseSqlServer(connectionString);

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
```

---

## 6. Migrations

### 6.1 Initial Migration Commands

```bash
# From solution root
cd src/InventoryManagement.Infrastructure

# Add initial migration
dotnet ef migrations add InitialCreate \
    --project InventoryManagement.Infrastructure.csproj \
    --startup-project ../InventoryManagement.Web/InventoryManagement.Web.csproj \
    --output-dir Persistence/Migrations

# Update database (creates LocalDB instance)
dotnet ef database update \
    --project InventoryManagement.Infrastructure.csproj \
    --startup-project ../InventoryManagement.Web/InventoryManagement.Web.csproj
```

### 6.2 Migration File Structure

```
Persistence/Migrations/
├── 20261209120000_InitialCreate.cs
├── 20261209120000_InitialCreate.Designer.cs
└── ApplicationDbContextModelSnapshot.cs
```

---

## 7. Seed Data

### 7.1 DatabaseSeeder

```csharp
// InventoryManagement.Infrastructure/Seed/DatabaseSeeder.cs
namespace InventoryManagement.Infrastructure.Seed;

using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken ct = default)
    {
        if (await context.Products.AnyAsync(ct))
            return; // Already seeded

        var products = new List<Product>
        {
            new("LAPTOP-001", "Dell XPS 15 Laptop", "15.6\" 4K OLED, 32GB RAM, 1TB SSD", 5),
            new("MOUSE-001", "Logitech MX Master 3S", "Wireless ergonomic mouse, 8000 DPI", 10),
            new("KEYBOARD-001", "Keychron K2 v2", "Mechanical keyboard, 75% layout, RGB", 8),
            new("MONITOR-001", "LG 27\" 4K Monitor", "27\" IPS, 4K UHD, USB-C", 3),
            new("HEADSET-001", "Sony WH-1000XM5", "Noise cancelling wireless headphones", 5),
            new("DOCK-001", "CalDigit TS4 Dock", "Thunderbolt 4, 18 ports", 2),
            new("WEBCAM-001", "Logitech Brio 4K", "4K Ultra HD webcam with HDR", 5),
            new("SSD-001", "Samsung 990 Pro 2TB", "NVMe M.2 SSD, 7450 MB/s", 10)
        };

        await context.Products.AddRangeAsync(products, ct);
        await context.SaveChangesAsync(ct);

        // Add initial stock movements for each product
        var movements = new List<StockMovement>
        {
            // Laptops - 8 in stock
            StockMovement.Create(products[0].Id, MovementType.In, 10, "Initial stock"),
            StockMovement.Create(products[0].Id, MovementType.Out, 2, "Sold to customer"),

            // Mice - 15 in stock
            StockMovement.Create(products[1].Id, MovementType.In, 20, "Initial stock"),
            StockMovement.Create(products[1].Id, MovementType.Out, 5, "Sold to customer"),

            // Keyboards - 12 in stock
            StockMovement.Create(products[2].Id, MovementType.In, 15, "Initial stock"),
            StockMovement.Create(products[2].Id, MovementType.Out, 3, "Sold to customer"),

            // Monitors - 2 in stock (below reorder level of 3)
            StockMovement.Create(products[3].Id, MovementType.In, 5, "Initial stock"),
            StockMovement.Create(products[3].Id, MovementType.Out, 3, "Sold to customer"),

            // Headsets - 7 in stock
            StockMovement.Create(products[4].Id, MovementType.In, 10, "Initial stock"),
            StockMovement.Create(products[4].Id, MovementType.Out, 3, "Sold to customer"),

            // Docks - 1 in stock (below reorder level of 2)
            StockMovement.Create(products[5].Id, MovementType.In, 3, "Initial stock"),
            StockMovement.Create(products[5].Id, MovementType.Out, 2, "Sold to customer"),

            // Webcams - 5 in stock (at reorder level of 5)
            StockMovement.Create(products[6].Id, MovementType.In, 8, "Initial stock"),
            StockMovement.Create(products[6].Id, MovementType.Out, 3, "Sold to customer"),

            // SSDs - 20 in stock
            StockMovement.Create(products[7].Id, MovementType.In, 25, "Initial stock"),
            StockMovement.Create(products[7].Id, MovementType.Out, 5, "Sold to customer"),
        };

        await context.StockMovements.AddRangeAsync(movements, ct);
        await context.SaveChangesAsync(ct);
    }
}
```

### 7.2 Seed Data Summary

| Product | SKU | Reorder | Initial In | Initial Out | Current Stock | Status |
|---------|-----|---------|------------|-------------|---------------|--------|
| Dell XPS 15 | LAPTOP-001 | 5 | 10 | 2 | 8 | OK |
| MX Master 3S | MOUSE-001 | 10 | 20 | 5 | 15 | OK |
| Keychron K2 | KEYBOARD-001 | 8 | 15 | 3 | 12 | OK |
| LG 27" 4K | MONITOR-001 | 3 | 5 | 3 | 2 | **Low** |
| WH-1000XM5 | HEADSET-001 | 5 | 10 | 3 | 7 | OK |
| CalDigit TS4 | DOCK-001 | 2 | 3 | 2 | 1 | **Low** |
| Brio 4K | WEBCAM-001 | 5 | 8 | 3 | 5 | **At Reorder** |
| 990 Pro 2TB | SSD-001 | 10 | 25 | 5 | 20 | OK |

**Dashboard Expectations:**
- Total Active SKUs: 8
- Below/At Reorder: 3 (Monitor, Dock, Webcam)

---

## 8. Stock Calculation Query

### 8.1 SQL Aggregation (EF Core Translation)

```csharp
// Used in repository for efficient stock calculation
public async Task<int> GetCurrentStockAsync(int productId, CancellationToken ct)
{
    return await _context.StockMovements
        .Where(m => m.ProductId == productId)
        .SumAsync(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity, ct);
}
```

**EF Core translates this to:**
```sql
SELECT SUM(CASE WHEN [Type] = 1 THEN [Quantity] ELSE -[Quantity] END)
FROM [StockMovements]
WHERE [ProductId] = @productId
```

### 8.2 Product List Projection (Includes Calculated Stock)

```csharp
// Efficient projection for product list with calculated stock
var query = _context.Products
    .Where(p => p.IsActive) // or include inactive based on query
    .Select(p => new ProductListItemDto
    {
        Id = p.Id,
        Sku = p.Sku,
        Name = p.Name,
        ReorderLevel = p.ReorderLevel,
        IsActive = p.IsActive,
        CurrentStock = p.Movements
            .Where(m => m.ProductId == p.Id)
            .Sum(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity)
    });
```

**Note:** For pagination with sorting by calculated stock, this projection must be database-translatable. EF Core 8+ handles this well. If issues arise, use a SQL view or computed column as fallback.

---

## 9. Database Integrity Rules Enforcement

| Rule | Database Level | Application Level |
|------|----------------|-------------------|
| Unique SKU | ✅ Unique Index | ✅ FluentValidation + exception handling |
| Positive Quantity | ✅ CHECK (Quantity > 0) | ✅ Domain entity validation |
| Non-negative ReorderLevel | ✅ CHECK (ReorderLevel >= 0) | ✅ Domain entity validation |
| Valid MovementType | ✅ CHECK (Type IN (1,2)) | ✅ Enum type safety |
| FK Relationship | ✅ FK Constraint | ✅ Repository validation |
| No hard delete with movements | ✅ ON DELETE NO ACTION | ✅ Soft delete only |
| Optimistic concurrency | ✅ ROWVERSION | ✅ RowVersion + StockRevision |

---

## 10. Next Steps

1. **Document 04**: Application Design (use cases, DTOs, validators, handlers)
2. **Document 05**: Concurrency Design (detailed transaction workflow)
3. **Document 06**: UI/UX Specification
4. **Document 07**: Implementation Plan

---

*This document defines the domain model and database schema. All implementation must match these specifications exactly.*