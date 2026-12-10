namespace InventoryManagement.Application.Products.Commands;

using InventoryManagement.Application.Common;

public sealed record DeactivateProductCommand(int ProductId, byte[] RowVersion) : ICommand<Result>;