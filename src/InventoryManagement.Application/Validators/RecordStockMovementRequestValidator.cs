namespace InventoryManagement.Application.Validators;

using FluentValidation;
using InventoryManagement.Application.StockMovements.DTOs;

public sealed class RecordStockMovementRequestValidator : AbstractValidator<RecordStockMovementRequest>
{
    public RecordStockMovementRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("Invalid product ID");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Invalid movement type");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be a positive integer");

        RuleFor(x => x.Note)
            .MaximumLength(500).WithMessage("Note must not exceed 500 characters");
    }
}