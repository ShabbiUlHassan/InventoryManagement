namespace InventoryManagement.Application.Products.DTOs;

public sealed record CreateProductRequest(
    string Sku,
    string Name,
    string? Description,
    int ReorderLevel
);