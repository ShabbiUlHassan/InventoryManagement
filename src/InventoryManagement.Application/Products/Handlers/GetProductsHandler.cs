namespace InventoryManagement.Application.Products.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Application.Products.Queries;

public sealed class GetProductsHandler
{
    private readonly IProductRepository _repository;

    public GetProductsHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<ProductListItemDto>> Handle(GetProductsQuery query, CancellationToken ct)
    {
        return await _repository.GetPagedAsync(query.Query, ct);
    }
}