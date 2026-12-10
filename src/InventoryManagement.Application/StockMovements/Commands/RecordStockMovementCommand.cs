namespace InventoryManagement.Application.StockMovements.Commands;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.StockMovements.DTOs;

public sealed record RecordStockMovementCommand(RecordStockMovementRequest Request) : ICommand<Result<StockMovementDto>>;