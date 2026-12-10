namespace InventoryManagement.Web.ViewModels.Products;

public sealed record CreateProductViewModel
{
    public string Sku { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int ReorderLevel { get; init; }
}