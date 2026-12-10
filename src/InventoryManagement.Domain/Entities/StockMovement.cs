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