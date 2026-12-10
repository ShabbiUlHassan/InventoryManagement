namespace InventoryManagement.Domain.Exceptions;

public sealed class DuplicateSkuException : DomainException
{
    public string Sku { get; }

    public DuplicateSkuException(string sku)
        : base($"SKU '{sku}' already exists. Please choose a different SKU.")
    {
        Sku = sku;
    }
}