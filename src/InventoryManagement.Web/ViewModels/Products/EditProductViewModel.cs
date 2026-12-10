namespace InventoryManagement.Web.ViewModels.Products;

public sealed record EditProductViewModel
{
    public int Id { get; init; }
    public string Sku { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int ReorderLevel { get; init; }
    public bool IsActive { get; init; }
    public byte[] RowVersion { get; init; } = Array.Empty<byte>();
}