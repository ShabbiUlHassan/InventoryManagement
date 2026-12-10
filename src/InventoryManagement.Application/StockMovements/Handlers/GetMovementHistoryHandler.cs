namespace InventoryManagement.Application.StockMovements.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Application.StockMovements.Queries;

public sealed class GetMovementHistoryHandler
{
    private readonly IStockMovementRepository _repository;

    public GetMovementHistoryHandler(IStockMovementRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<StockMovementDto>> Handle(GetMovementHistoryQuery query, CancellationToken ct)
    {
        return await _repository.GetPagedByProductIdAsync(query.ProductId, query.PageNumber, query.PageSize, ct);
    }
}