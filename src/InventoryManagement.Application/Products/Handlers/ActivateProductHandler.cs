namespace InventoryManagement.Application.Products.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Products.Commands;
using Microsoft.EntityFrameworkCore;

public sealed class ActivateProductHandler
{
    private readonly IProductRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ActivateProductHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(ActivateProductCommand command, CancellationToken ct)
    {
        var product = await _repository.GetByIdAsync(command.ProductId, ct);
        if (product is null)
            return Result.Failure($"Product with ID {command.ProductId} not found.");

        _repository.AttachWithOriginalRowVersion(product, command.RowVersion);

        try
        {
            product.Activate();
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
