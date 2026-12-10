namespace InventoryManagement.Application.StockMovements.DTOs;

using InventoryManagement.Domain.Enums;

public sealed record RecordStockMovementRequest(
    int ProductId,
    MovementType Type,
    int Quantity,
    string? Note
);
