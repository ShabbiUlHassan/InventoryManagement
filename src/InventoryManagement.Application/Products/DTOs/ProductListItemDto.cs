namespace InventoryManagement.Application.Products.DTOs;

public sealed record ProductListItemDto(
    int Id,
    string Sku,
    string Name,
    int CurrentStock,
    int ReorderLevel,
    bool IsActive,
    bool IsLowStock
);