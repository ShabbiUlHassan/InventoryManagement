namespace InventoryManagement.Infrastructure.Persistence.Repositories;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<Product?> GetBySkuAsync(string sku, CancellationToken ct)
    {
        var normalizedSku = sku.Trim().ToUpperInvariant();
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Sku == normalizedSku, ct);
    }

    public async Task<PagedResult<ProductListItemDto>> GetPagedAsync(ProductListQuery query, CancellationToken ct)
    {
        var normalizedSearch = query.SearchTerm?.Trim().ToUpperInvariant();

        var baseQuery = _context.Products.AsNoTracking();

        if (!query.IncludeInactive)
        {
            baseQuery = baseQuery.Where(p => p.IsActive);
        }

        if (!string.IsNullOrEmpty(normalizedSearch))
        {
            baseQuery = baseQuery.Where(p =>
                p.Sku.Contains(normalizedSearch) ||
                p.Name.ToUpper().Contains(normalizedSearch));
        }

        var totalItems = await baseQuery.CountAsync(ct);

        // Apply sorting
        var sortedQuery = query.ValidatedSortBy switch
        {
            "Name" => query.ValidatedSortDirection == "asc"
                ? baseQuery.OrderBy(p => p.Name)
                : baseQuery.OrderByDescending(p => p.Name),
            "CurrentStock" => query.ValidatedSortDirection == "asc"
                ? baseQuery.OrderBy(p => p.Movements.Sum(m => m.Type == InventoryManagement.Domain.Enums.MovementType.In ? m.Quantity : -m.Quantity))
                : baseQuery.OrderByDescending(p => p.Movements.Sum(m => m.Type == InventoryManagement.Domain.Enums.MovementType.In ? m.Quantity : -m.Quantity)),
            "ReorderLevel" => query.ValidatedSortDirection == "asc"
                ? baseQuery.OrderBy(p => p.ReorderLevel)
                : baseQuery.OrderByDescending(p => p.ReorderLevel),
            _ => query.ValidatedSortDirection == "asc"
                ? baseQuery.OrderBy(p => p.Sku)
                : baseQuery.OrderByDescending(p => p.Sku)
        };

        // Secondary sort by SKU for stable pagination
        sortedQuery = query.ValidatedSortBy != "Sku" && query.ValidatedSortDirection == "asc"
            ? sortedQuery.ThenBy(p => p.Sku)
            : sortedQuery.ThenBy(p => p.Sku);

        var items = await sortedQuery
            .Skip((query.ValidatedPageNumber - 1) * query.ValidatedPageSize)
            .Take(query.ValidatedPageSize)
            .Select(p => new ProductListItemDto(
                p.Id,
                p.Sku,
                p.Name,
                p.Movements.Sum(m => m.Type == InventoryManagement.Domain.Enums.MovementType.In ? m.Quantity : -m.Quantity),
                p.ReorderLevel,
                p.IsActive,
                p.Movements.Sum(m => m.Type == InventoryManagement.Domain.Enums.MovementType.In ? m.Quantity : -m.Quantity) <= p.ReorderLevel
            ))
            .ToListAsync(ct);

        return new PagedResult<ProductListItemDto>(items, query.ValidatedPageNumber, query.ValidatedPageSize, totalItems);
    }

    public async Task<List<ProductWithStockDto>> GetActiveWithStockAsync(CancellationToken ct)
    {
        return await _context.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Select(p => new ProductWithStockDto(
                p.Id,
                p.Sku,
                p.Name,
                p.ReorderLevel,
                p.Movements.Sum(m => m.Type == InventoryManagement.Domain.Enums.MovementType.In ? m.Quantity : -m.Quantity)
            ))
            .ToListAsync(ct);
    }

    public async Task AddAsync(Product product, CancellationToken ct)
    {
        await _context.Products.AddAsync(product, ct);
    }

    public void Update(Product product)
    {
        _context.Products.Update(product);
    }

    public void AttachWithOriginalRowVersion(Product product, byte[] rowVersion)
    {
        var entry = _context.Entry(product);

        if (entry.State == EntityState.Detached)
        {
            _context.Products.Attach(product);
            entry = _context.Entry(product);
        }

        // Set the original RowVersion so EF Core uses it in WHERE clause.
        // Guard against a missing/empty token (e.g. a form that posted no
        // rowVersion): overwriting the tracked original value with an empty
        // byte[] makes the WHERE clause never match and produces a false
        // "modified by another user" concurrency conflict. The entity was
        // loaded fresh in this request, so its tracked original value is
        // already the current database value.
        if (rowVersion is { Length: > 0 })
            entry.Property("RowVersion").OriginalValue = rowVersion;
        entry.State = EntityState.Modified;
    }
}