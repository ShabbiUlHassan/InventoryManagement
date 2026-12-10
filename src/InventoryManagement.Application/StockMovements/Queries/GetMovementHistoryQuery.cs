namespace InventoryManagement.Application.StockMovements.Queries;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Products.Queries;
using InventoryManagement.Application.StockMovements.DTOs;

public sealed record GetMovementHistoryQuery(int ProductId, int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResult<StockMovementDto>>;