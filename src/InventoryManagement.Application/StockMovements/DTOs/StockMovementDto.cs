namespace InventoryManagement.Application.StockMovements.DTOs;

using InventoryManagement.Domain.Enums;

public sealed record StockMovementDto(
    int Id,
    MovementType Type,
    int Quantity,
    string? Note,
    DateTime CreatedUtc
);