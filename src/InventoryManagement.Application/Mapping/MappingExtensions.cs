namespace InventoryManagement.Application.Mapping;

using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;

public static class MappingExtensions
{
    public static ProductListItemDto ToListItemDto(this Product product, int currentStock)
    {
        return new ProductListItemDto(
            product.Id,
            product.Sku,
            product.Name,
            currentStock,
            product.ReorderLevel,
            product.IsActive,
            currentStock <= product.ReorderLevel
        );
    }

    public static StockMovementDto ToDto(this StockMovement movement)
    {
        return new StockMovementDto(
            movement.Id,
            movement.Type,
            movement.Quantity,
            movement.Note,
            movement.CreatedUtc
        );
    }
}