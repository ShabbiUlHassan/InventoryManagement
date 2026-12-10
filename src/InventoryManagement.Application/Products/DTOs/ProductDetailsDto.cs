namespace InventoryManagement.Application.Products.DTOs;

using InventoryManagement.Application.StockMovements.DTOs;

public sealed record ProductDetailsDto(
    int Id,
    string Sku,
    string Name,
    string? Description,
    int ReorderLevel,
    bool IsActive,
    int CurrentStock,
    bool IsLowStock,
    DateTime CreatedUtc,
    DateTime UpdatedUtc,
    IReadOnlyList<StockMovementDto> MovementHistory,
    byte[]? RowVersion
);