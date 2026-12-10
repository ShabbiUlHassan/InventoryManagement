namespace InventoryManagement.Application.Dashboard.DTOs;

public sealed record DashboardSummaryDto(
    int TotalActiveSkus,
    int LowStockCount,
    IReadOnlyList<LowStockProductDto> LowStockProducts
);

public sealed record LowStockProductDto(
    int Id,
    string Sku,
    string Name,
    int CurrentStock,
    int ReorderLevel
);