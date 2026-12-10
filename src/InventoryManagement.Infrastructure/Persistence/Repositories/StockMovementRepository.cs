namespace InventoryManagement.Infrastructure.Persistence.Repositories;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

public sealed class StockMovementRepository : IStockMovementRepository
{
    private readonly ApplicationDbContext _context;

    public StockMovementRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<StockMovement>> GetByProductIdAsync(int productId, CancellationToken ct)
    {
        return await _context.StockMovements
            .AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.CreatedUtc)
            .ToListAsync(ct);
    }

    public async Task<int> GetCurrentStockAsync(int productId, CancellationToken ct)
    {
        return await _context.StockMovements
            .Where(m => m.ProductId == productId)
            .SumAsync(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity, ct);
    }

    public async Task<PagedResult<StockMovementDto>> GetPagedByProductIdAsync(int productId, int pageNumber, int pageSize, CancellationToken ct)
    {
        var baseQuery = _context.StockMovements
            .AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.CreatedUtc);

        var totalItems = await baseQuery.CountAsync(ct);

        var items = await baseQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new StockMovementDto(
                m.Id,
                m.Type,
                m.Quantity,
                m.Note,
                m.CreatedUtc
            ))
            .ToListAsync(ct);

        return new PagedResult<StockMovementDto>(items, pageNumber, pageSize, totalItems);
    }

    public async Task AddAsync(StockMovement movement, CancellationToken ct)
    {
        await _context.StockMovements.AddAsync(movement, ct);
    }
}