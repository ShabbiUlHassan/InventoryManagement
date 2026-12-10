namespace InventoryManagement.Application.Products.DTOs;

public sealed record ProductWithStockDto(
    int Id,
    string Sku,
    string Name,
    int ReorderLevel,
    int CurrentStock
);