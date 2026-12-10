namespace InventoryManagement.Application.Products.Commands;

using InventoryManagement.Application.Common;

public sealed record ActivateProductCommand(int ProductId, byte[] RowVersion) : ICommand<Result>;
