namespace InventoryManagement.Application.Products.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Products.Commands;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Domain.Entities;

public sealed class CreateProductHandler
{
    private readonly IProductRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProductHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<int>> Handle(CreateProductCommand command, CancellationToken ct)
    {
        var existing = await _repository.GetBySkuAsync(command.Request.Sku, ct);
        if (existing is not null)
            return Result<int>.Failure($"SKU '{command.Request.Sku}' already exists.");

        var product = new Product(
            command.Request.Sku,
            command.Request.Name,
            command.Request.Description,
            command.Request.ReorderLevel
        );

        await _repository.AddAsync(product, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result<int>.Success(product.Id);
    }
}