namespace InventoryManagement.Application.Dashboard.Handlers;

using InventoryManagement.Application.Dashboard.DTOs;
using InventoryManagement.Application.Dashboard.Queries;
using InventoryManagement.Application.Interfaces;

public sealed class GetDashboardSummaryHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;

    public GetDashboardSummaryHandler(
        IProductRepository productRepository,
        IStockMovementRepository movementRepository)
    {
        _productRepository = productRepository;
        _movementRepository = movementRepository;
    }

    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery query, CancellationToken ct)
    {
        var products = await _productRepository.GetActiveWithStockAsync(ct);

        var lowStockProducts = products
            .Where(p => p.CurrentStock <= p.ReorderLevel)
            .Select(p => new LowStockProductDto(p.Id, p.Sku, p.Name, p.CurrentStock, p.ReorderLevel))
            .ToList();

        return new DashboardSummaryDto(
            TotalActiveSkus: products.Count,
            LowStockCount: lowStockProducts.Count,
            LowStockProducts: lowStockProducts
        );
    }
}