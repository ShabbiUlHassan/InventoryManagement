namespace InventoryManagement.Domain.Exceptions;

public sealed class ConcurrencyConflictException : DomainException
{
    public int CurrentStock { get; }

    public ConcurrencyConflictException(int currentStock)
        : base($"Another user has updated this product's stock. The latest available stock is {currentStock} units. Please review and try again.")
    {
        CurrentStock = currentStock;
    }
}