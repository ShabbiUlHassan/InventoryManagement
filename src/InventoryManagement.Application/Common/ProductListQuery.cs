namespace InventoryManagement.Application.Common;

public sealed class ProductListQuery
{
    public string? SearchTerm { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string SortBy { get; init; } = "Sku";
    public string SortDirection { get; init; } = "asc";
    public bool IncludeInactive { get; init; } = false;

    // Whitelist of allowed sort fields
    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Sku", "Name", "CurrentStock", "ReorderLevel"
    };

    public string ValidatedSortBy => AllowedSortFields.Contains(SortBy) ? SortBy : "Sku";
    public string ValidatedSortDirection => SortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
    public int ValidatedPageNumber => PageNumber < 1 ? 1 : PageNumber;
    public int ValidatedPageSize => PageSize is > 0 and <= 100 ? PageSize : 10;
}