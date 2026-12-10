namespace InventoryManagement.Web.ViewModels.Products;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Products.DTOs;

public sealed record ProductListViewModel(
    PagedResult<ProductListItemDto> Products,
    ProductListQuery Query
);