namespace InventoryManagement.Application.Products.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Products.Commands;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class UpdateProductHandler
{
    private readonly IProductRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProductHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateProductCommand command, CancellationToken ct)
    {
        var product = await _repository.GetByIdAsync(command.Request.Id, ct);
        if (product is null)
            return Result.Failure($"Product with ID {command.Request.Id} not found.");

        _repository.AttachWithOriginalRowVersion(product, command.Request.RowVersion);

        try
        {
            product.UpdateDetails(
                command.Request.Name,
                command.Request.Description,
                command.Request.ReorderLevel
            );

            if (!command.Request.IsActive && product.IsActive)
            {
                product.Deactivate();
            }
            else if (command.Request.IsActive && !product.IsActive)
            {
                product.Activate();
            }

            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("This product was modified by another user. Please reload and try again.");
        }
    }
}