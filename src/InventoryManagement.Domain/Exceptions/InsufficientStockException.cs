namespace InventoryManagement.Domain.Exceptions;

public sealed class InsufficientStockException : DomainException
{
    public int AvailableStock { get; }
    public int RequestedQuantity { get; }

    public InsufficientStockException(int availableStock, int requestedQuantity)
        : base($"Insufficient stock. Only {availableStock} units available. Requested: {requestedQuantity}.")
    {
        AvailableStock = availableStock;
        RequestedQuantity = requestedQuantity;
    }
}