namespace InventoryManagement.Application.Products.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Mapping;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Application.Products.Queries;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;

public sealed class GetProductDetailsHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;

    public GetProductDetailsHandler(
        IProductRepository productRepository,
        IStockMovementRepository movementRepository)
    {
        _productRepository = productRepository;
        _movementRepository = movementRepository;
    }

    public async Task<Result<ProductDetailsDto>> Handle(GetProductDetailsQuery query, CancellationToken ct)
    {
        var product = await _productRepository.GetByIdAsync(query.ProductId, ct);
        if (product is null)
            return Result<ProductDetailsDto>.Failure($"Product with ID {query.ProductId} not found.");

        var movements = await _movementRepository.GetByProductIdAsync(query.ProductId, ct);
        var currentStock = movements.Sum(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity);

        var dto = new ProductDetailsDto(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.ReorderLevel,
            product.IsActive,
            currentStock,
            currentStock <= product.ReorderLevel,
            product.CreatedUtc,
            product.UpdatedUtc,
            movements.Select(m => m.ToDto()).ToList(),
            product.RowVersion
        );

        return Result<ProductDetailsDto>.Success(dto);
    }
}