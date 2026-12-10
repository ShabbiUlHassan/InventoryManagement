namespace InventoryManagement.Application.Interfaces;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Domain.Entities;

public interface IStockMovementRepository
{
    Task<List<StockMovement>> GetByProductIdAsync(int productId, CancellationToken ct);
    Task<int> GetCurrentStockAsync(int productId, CancellationToken ct);
    Task<PagedResult<StockMovementDto>> GetPagedByProductIdAsync(int productId, int pageNumber, int pageSize, CancellationToken ct);
    Task AddAsync(StockMovement movement, CancellationToken ct);
}