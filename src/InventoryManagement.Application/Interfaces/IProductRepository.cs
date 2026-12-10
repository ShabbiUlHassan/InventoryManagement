namespace InventoryManagement.Application.Interfaces;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Domain.Entities;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken ct);
    Task<Product?> GetBySkuAsync(string sku, CancellationToken ct);
    Task<PagedResult<ProductListItemDto>> GetPagedAsync(ProductListQuery query, CancellationToken ct);
    Task<List<ProductWithStockDto>> GetActiveWithStockAsync(CancellationToken ct);
    Task AddAsync(Product product, CancellationToken ct);
    void Update(Product product);
    void AttachWithOriginalRowVersion(Product product, byte[] rowVersion);
}