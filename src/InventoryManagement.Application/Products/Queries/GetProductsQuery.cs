namespace InventoryManagement.Application.Products.Queries;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Products.DTOs;

public sealed record GetProductsQuery(ProductListQuery Query) : IQuery<PagedResult<ProductListItemDto>>;

public interface IQuery<TResult> { }