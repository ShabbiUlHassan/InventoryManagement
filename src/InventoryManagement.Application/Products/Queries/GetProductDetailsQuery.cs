namespace InventoryManagement.Application.Products.Queries;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Products.DTOs;

public sealed record GetProductDetailsQuery(int ProductId) : IQuery<Result<ProductDetailsDto>>;