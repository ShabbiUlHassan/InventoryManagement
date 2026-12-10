namespace InventoryManagement.Web.ViewModels.Products;

using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Domain.Enums;

public sealed record ProductDetailsViewModel(
    ProductDetailsDto Product,
    RecordMovementViewModel MovementForm
);

public sealed record RecordMovementViewModel
{
    public int ProductId { get; init; }
    public MovementType Type { get; init; } = MovementType.In;
    public int Quantity { get; init; }
    public string? Note { get; init; }
}
