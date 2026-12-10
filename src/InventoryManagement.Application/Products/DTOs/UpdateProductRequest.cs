namespace InventoryManagement.Application.Products.DTOs;

public sealed record UpdateProductRequest(
    int Id,
    string Name,
    string? Description,
    int ReorderLevel,
    bool IsActive,
    byte[] RowVersion
);