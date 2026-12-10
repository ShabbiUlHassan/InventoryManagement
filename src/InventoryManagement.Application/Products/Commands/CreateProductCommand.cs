namespace InventoryManagement.Application.Products.Commands;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Products.DTOs;

public sealed record CreateProductCommand(CreateProductRequest Request) : ICommand<Result<int>>;