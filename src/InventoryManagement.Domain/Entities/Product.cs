namespace InventoryManagement.Domain.Entities;

using InventoryManagement.Domain.Enums;
using InventoryManagement.Domain.Exceptions;

public sealed class Product
{
    // EF Core only — placeholders satisfy CS8618; EF overwrites them when materializing.
    // No outside code can call this (private), so an empty Sku/Name is never observable.
    private Product()
    {
        Sku = string.Empty;
        Name = string.Empty;
    }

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

    public void Activate()
    {
        if (IsActive)
            throw new InvalidOperationException("Product is already active");
        IsActive = true;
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