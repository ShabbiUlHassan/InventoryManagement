
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Mapping;
using InventoryManagement.Application.StockMovements.Commands;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using InventoryManagement.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Application.StockMovements.Handlers;
/// <summary>
/// Handles requests to record stock movements.
/// </summary>
public sealed class RecordStockMovementHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RecordStockMovementHandler> _logger;
    /// <summary>
    /// Handles requests to record stock movements.
    /// </summary>
    public RecordStockMovementHandler(
        IProductRepository productRepository,
        IStockMovementRepository movementRepository,
        IUnitOfWork unitOfWork,
        ILogger<RecordStockMovementHandler> logger)
    {
        _productRepository = productRepository;
        _movementRepository = movementRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }
    /// <summary>
    /// Handles requests to record stock movements.
    /// </summary>
    public async Task<Result<StockMovementDto>> Handle(RecordStockMovementCommand command, CancellationToken ct)
    {
        var request = command.Request;
        var productId = request.ProductId;

        // 1. Begin explicit transaction for concurrency control
        await _unitOfWork.BeginTransactionAsync(ct);

        try
        {
            // 2. Load product with RowVersion (tracked by EF Core)
            var product = await _productRepository.GetByIdAsync(productId, ct);
            if (product is null)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return Result<StockMovementDto>.Failure($"Product with ID {productId} not found.");
            }

            if (!product.IsActive)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return Result<StockMovementDto>.Failure("Cannot record movements for a deactivated product.");
            }

            // 3. Calculate CURRENT stock within transaction (fresh read)
            var currentStock = await _movementRepository.GetCurrentStockAsync(productId, ct);

            // 4. Validate business rules
            if (request.Type == MovementType.Out)
            {
                if (request.Quantity > currentStock)
                {
                    await _unitOfWork.RollbackTransactionAsync(ct);
                    _logger.LogWarning("Insufficient stock for product {ProductId}. Available: {Available}, Requested: {Requested}",
                        productId, currentStock, request.Quantity);
                    return Result<StockMovementDto>.Failure(
                        $"Insufficient stock. Only {currentStock} units available. Requested: {request.Quantity}.");
                }
            }

            // 5. Create movement
            var movement = StockMovement.Create(productId, request.Type, request.Quantity, request.Note);
            await _movementRepository.AddAsync(movement, ct);

            // 6. Increment StockRevision (forces Product row update + RowVersion change)
            product.IncrementStockRevision();
            _productRepository.Update(product);

            // 7. SaveChanges - EF Core checks RowVersion
            await _unitOfWork.SaveChangesAsync(ct);

            // 8. Commit transaction
            await _unitOfWork.CommitTransactionAsync(ct);

            var newStock = currentStock + (request.Type == MovementType.In ? request.Quantity : -request.Quantity);
            _logger.LogInformation("Stock {Type} recorded: Product {ProductId}, Qty {Qty}, NewStock {NewStock}",
                request.Type, productId, request.Quantity, newStock);

            return Result<StockMovementDto>.Success(movement.ToDto());
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // 9. Concurrency conflict - rollback and return fresh stock
            await _unitOfWork.RollbackTransactionAsync(ct);

            // Recalculate stock AFTER rollback (fresh read from DB)
            var freshStock = await _movementRepository.GetCurrentStockAsync(productId, ct);

            _logger.LogWarning(ex, "Concurrency conflict on Product {ProductId}. Fresh stock: {Stock}", productId, freshStock);

            return Result<StockMovementDto>.Failure(
                $"Another user has updated this product's stock. The latest available stock is {freshStock} units. Please review and try again.");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            _logger.LogError(ex, "Unexpected error recording stock movement for Product {ProductId}", productId);
            return Result<StockMovementDto>.Failure("An unexpected error occurred. Please try again.");
        }
    }
}