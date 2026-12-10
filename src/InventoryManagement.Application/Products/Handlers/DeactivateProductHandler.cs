namespace InventoryManagement.Application.Products.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Products.Commands;
using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class DeactivateProductHandler
{
    private readonly IProductRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivateProductHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeactivateProductCommand command, CancellationToken ct)
    {
        var product = await _repository.GetByIdAsync(command.ProductId, ct);
        if (product is null)
            return Result.Failure($"Product with ID {command.ProductId} not found.");

        _repository.AttachWithOriginalRowVersion(product, command.RowVersion);

        try
        {
            product.Deactivate();
            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("This product was modified by another user. Please reload and try again.");
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}