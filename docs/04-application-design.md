# 04 - Application Design

## Inventory Management System

**Document Version:** 1.0  
**Date:** 2026-12-09  
**Status:** Phase 1 - Application Layer Design  

---

## 1. Application Layer Overview

The Application layer contains all business use cases, DTOs, interfaces, and validation logic. It depends **only** on the Domain layer.

```
InventoryManagement.Application/
├── Interfaces/
│   ├── IProductRepository.cs
│   ├── IStockMovementRepository.cs
│   └── IUnitOfWork.cs
├── Common/
│   ├── Result.cs
│   ├── PagedResult.cs
│   └── ProductListQuery.cs
├── Products/
│   ├── Commands/
│   │   ├── CreateProductCommand.cs
│   │   ├── UpdateProductCommand.cs
│   │   └── DeactivateProductCommand.cs
│   ├── Queries/
│   │   ├── GetProductsQuery.cs
│   │   └── GetProductDetailsQuery.cs
│   ├── DTOs/
│   │   ├── CreateProductRequest.cs
│   │   ├── UpdateProductRequest.cs
│   │   ├── ProductListItemDto.cs
│   │   └── ProductDetailsDto.cs
│   └── Handlers/
│       ├── CreateProductHandler.cs
│       ├── UpdateProductHandler.cs
│       ├── DeactivateProductHandler.cs
│       ├── GetProductsHandler.cs
│       └── GetProductDetailsHandler.cs
├── StockMovements/
│   ├── Commands/
│   │   └── RecordStockMovementCommand.cs
│   ├── Queries/
│   │   └── GetMovementHistoryQuery.cs
│   ├── DTOs/
│   │   ├── RecordStockMovementRequest.cs
│   │   └── StockMovementDto.cs
│   └── Handlers/
│       ├── RecordStockMovementHandler.cs
│       └── GetMovementHistoryHandler.cs
├── Dashboard/
│   ├── Queries/
│   │   └── GetDashboardSummaryQuery.cs
│   ├── DTOs/
│   │   └── DashboardSummaryDto.cs
│   └── Handlers/
│       └── GetDashboardSummaryHandler.cs
├── Validators/
│   ├── CreateProductRequestValidator.cs
│   ├── UpdateProductRequestValidator.cs
│   └── RecordStockMovementRequestValidator.cs
├── Mapping/
│   └── MappingExtensions.cs
└── DependencyInjection.cs
```

---

## 2. Common Types

### 2.1 Result Pattern

```csharp
// InventoryManagement.Application/Common/Result.cs
namespace InventoryManagement.Application.Common;

public class Result
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public IReadOnlyList<string> Errors { get; }

    protected Result(bool isSuccess, string? error, IReadOnlyList<string>? errors = null)
    {
        IsSuccess = isSuccess;
        Error = error;
        Errors = errors ?? Array.Empty<string>();
    }

    public static Result Success() => new(true, null);
    public static Result Failure(string error) => new(false, error);
    public static Result Failure(IReadOnlyList<string> errors) => new(false, null, errors);
}

public class Result<T> : Result
{
    public T? Value { get; }

    private Result(T value) : base(true, null) => Value = value;
    private Result(string error) : base(false, error) => Value = default;
    private Result(IReadOnlyList<string> errors) : base(false, null, errors) => Value = default;

    public static Result<T> Success(T value) => new(value);
    public static new Result<T> Failure(string error) => new(error);
    public static new Result<T> Failure(IReadOnlyList<string> errors) => new(errors);
}
```

---

### 2.2 PagedResult

```csharp
// InventoryManagement.Application/Common/PagedResult.cs
namespace InventoryManagement.Application.Common;

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; }
    public int PageNumber { get; }
    public int PageSize { get; }
    public int TotalItems { get; }
    public int TotalPages { get; }
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;

    public PagedResult(IReadOnlyList<T> items, int pageNumber, int pageSize, int totalItems)
    {
        Items = items;
        PageNumber = pageNumber;
        PageSize = pageSize;
        TotalItems = totalItems;
        TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
    }
}
```

---

### 2.3 ProductListQuery

```csharp
// InventoryManagement.Application/Common/ProductListQuery.cs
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
```

---

## 3. Product Use Cases

### 3.1 DTOs

```csharp
// InventoryManagement.Application/Products/DTOs/CreateProductRequest.cs
namespace InventoryManagement.Application.Products.DTOs;

public sealed record CreateProductRequest(
    string Sku,
    string Name,
    string? Description,
    int ReorderLevel
);

// InventoryManagement.Application/Products/DTOs/UpdateProductRequest.cs
public sealed record UpdateProductRequest(
    int Id,
    string Name,
    string? Description,
    int ReorderLevel,
    bool IsActive,
    byte[] RowVersion  // For optimistic concurrency
);

// InventoryManagement.Application/Products/DTOs/ProductListItemDto.cs
public sealed record ProductListItemDto(
    int Id,
    string Sku,
    string Name,
    int CurrentStock,
    int ReorderLevel,
    bool IsActive,
    bool IsLowStock
);

// InventoryManagement.Application/Products/DTOs/ProductDetailsDto.cs
public sealed record ProductDetailsDto(
    int Id,
    string Sku,
    string Name,
    string? Description,
    int ReorderLevel,
    bool IsActive,
    int CurrentStock,
    bool IsLowStock,
    DateTime CreatedUtc,
    DateTime UpdatedUtc,
    IReadOnlyList<StockMovementDto> MovementHistory
);
```

---

### 3.2 Queries

```csharp
// InventoryManagement.Application/Products/Queries/GetProductsQuery.cs
namespace InventoryManagement.Application.Products.Queries;

using InventoryManagement.Application.Common;

public sealed record GetProductsQuery(ProductListQuery Query) : IQuery<PagedResult<ProductListItemDto>>;

// InventoryManagement.Application/Products/Queries/GetProductDetailsQuery.cs
public sealed record GetProductDetailsQuery(int ProductId) : IQuery<Result<ProductDetailsDto>>;
```

---

### 3.3 Commands

```csharp
// InventoryManagement.Application/Products/Commands/CreateProductCommand.cs
namespace InventoryManagement.Application.Products.Commands;

using InventoryManagement.Application.Common;

public sealed record CreateProductCommand(CreateProductRequest Request) : ICommand<Result<int>>;

// InventoryManagement.Application/Products/Commands/UpdateProductCommand.cs
public sealed record UpdateProductCommand(UpdateProductRequest Request) : ICommand<Result>;

// InventoryManagement.Application/Products/Commands/DeactivateProductCommand.cs
public sealed record DeactivateProductCommand(int ProductId, byte[] RowVersion) : ICommand<Result>;
```

---

### 3.4 Handlers

```csharp
// InventoryManagement.Application/Products/Handlers/GetProductsHandler.cs
namespace InventoryManagement.Application.Products.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Application.Products.Queries;

public sealed class GetProductsHandler
{
    private readonly IProductRepository _repository;

    public GetProductsHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<ProductListItemDto>> Handle(GetProductsQuery query, CancellationToken ct)
    {
        return await _repository.GetPagedAsync(query.Query, ct);
    }
}

// InventoryManagement.Application/Products/Handlers/GetProductDetailsHandler.cs
public sealed class GetProductDetailsHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;

    public GetProductDetailsHandler(
        IProductRepository productRepository,
        IStockMovementRepository movementRepository)
    {
        _productRepository = productRepository;
        _movementRepository = movementRepository;
    }

    public async Task<Result<ProductDetailsDto>> Handle(GetProductDetailsQuery query, CancellationToken ct)
    {
        var product = await _productRepository.GetByIdAsync(query.ProductId, ct);
        if (product is null)
            return Result<ProductDetailsDto>.Failure($"Product with ID {query.ProductId} not found.");

        var movements = await _movementRepository.GetByProductIdAsync(query.ProductId, ct);
        var currentStock = movements.Sum(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity);

        var dto = new ProductDetailsDto(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.ReorderLevel,
            product.IsActive,
            currentStock,
            currentStock <= product.ReorderLevel,
            product.CreatedUtc,
            product.UpdatedUtc,
            movements.Select(m => m.ToDto()).ToList()
        );

        return Result<ProductDetailsDto>.Success(dto);
    }
}

// InventoryManagement.Application/Products/Handlers/CreateProductHandler.cs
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
        // Check duplicate SKU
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

// InventoryManagement.Application/Products/Handlers/UpdateProductHandler.cs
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

        // Concurrency check - EF Core handles RowVersion on SaveChanges
        // We attach the original RowVersion to the entity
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

            await _unitOfWork.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("This product was modified by another user. Please reload and try again.");
        }
    }
}

// InventoryManagement.Application/Products/Handlers/DeactivateProductHandler.cs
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
    }
}
```

---

## 4. Stock Movement Use Cases

### 4.1 DTOs

```csharp
// InventoryManagement.Application/StockMovements/DTOs/RecordStockMovementRequest.cs
namespace InventoryManagement.Application.StockMovements.DTOs;

public sealed record RecordStockMovementRequest(
    int ProductId,
    MovementType Type,
    int Quantity,
    string? Note
);

// InventoryManagement.Application/StockMovements/DTOs/StockMovementDto.cs
public sealed record StockMovementDto(
    int Id,
    MovementType Type,
    int Quantity,
    string? Note,
    DateTime CreatedUtc
);
```

---

### 4.2 Commands & Queries

```csharp
// InventoryManagement.Application/StockMovements/Commands/RecordStockMovementCommand.cs
namespace InventoryManagement.Application.StockMovements.Commands;

using InventoryManagement.Application.Common;

public sealed record RecordStockMovementCommand(RecordStockMovementRequest Request) : ICommand<Result<StockMovementDto>>;

// InventoryManagement.Application/StockMovements/Queries/GetMovementHistoryQuery.cs
public sealed record GetMovementHistoryQuery(int ProductId, int PageNumber = 1, int PageSize = 20) 
    : IQuery<PagedResult<StockMovementDto>>;
```

---

### 4.3 Handlers

```csharp
// InventoryManagement.Application/StockMovements/Handlers/RecordStockMovementHandler.cs
namespace InventoryManagement.Application.StockMovements.Handlers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.StockMovements.Commands;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using InventoryManagement.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

public sealed class RecordStockMovementHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RecordStockMovementHandler> _logger;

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

    public async Task<Result<StockMovementDto>> Handle(RecordStockMovementCommand command, CancellationToken ct)
    {
        var request = command.Request;
        var productId = request.ProductId;

        // Start explicit transaction for concurrency control
        await _unitOfWork.BeginTransactionAsync(ct);

        try
        {
            // 1. Load product with RowVersion (for optimistic concurrency)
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

            // 2. Calculate current stock from database (fresh read within transaction)
            var currentStock = await _movementRepository.GetCurrentStockAsync(productId, ct);

            // 3. Validate business rules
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

            // 4. Create movement
            var movement = StockMovement.Create(productId, request.Type, request.Quantity, request.Note);
            await _movementRepository.AddAsync(movement, ct);

            // 5. Increment StockRevision (forces Product row update + RowVersion change)
            product.IncrementStockRevision();
            _productRepository.Update(product);

            // 6. Save - EF Core checks RowVersion matches database
            await _unitOfWork.SaveChangesAsync(ct);

            // 7. Commit transaction
            await _unitOfWork.CommitTransactionAsync(ct);

            _logger.LogInformation("Stock movement recorded: Product {ProductId}, Type {Type}, Quantity {Quantity}, NewStock {NewStock}",
                productId, request.Type, request.Quantity, currentStock + (request.Type == MovementType.In ? request.Quantity : -request.Quantity));

            return Result<StockMovementDto>.Success(movement.ToDto());
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            
            // Recalculate current stock after conflict
            var freshStock = await _movementRepository.GetCurrentStockAsync(productId, ct);
            
            _logger.LogWarning(ex, "Concurrency conflict recording stock movement for product {ProductId}. Fresh stock: {Stock}",
                productId, freshStock);
            
            return Result<StockMovementDto>.Failure(
                $"Another user has updated this product's stock. The latest available stock is {freshStock} units. Please review and try again.");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            _logger.LogError(ex, "Unexpected error recording stock movement for product {ProductId}", productId);
            return Result<StockMovementDto>.Failure("An unexpected error occurred. Please try again.");
        }
    }
}

// InventoryManagement.Application/StockMovements/Handlers/GetMovementHistoryHandler.cs
public sealed class GetMovementHistoryHandler
{
    private readonly IStockMovementRepository _repository;

    public GetMovementHistoryHandler(IStockMovementRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<StockMovementDto>> Handle(GetMovementHistoryQuery query, CancellationToken ct)
    {
        return await _repository.GetPagedByProductIdAsync(query.ProductId, query.PageNumber, query.PageSize, ct);
    }
}
```

---

## 5. Dashboard Use Case

### 5.1 DTO

```csharp
// InventoryManagement.Application/Dashboard/DTOs/DashboardSummaryDto.cs
namespace InventoryManagement.Application.Dashboard.DTOs;

public sealed record DashboardSummaryDto(
    int TotalActiveSkus,
    int LowStockCount,
    IReadOnlyList<LowStockProductDto> LowStockProducts
);

public sealed record LowStockProductDto(
    int Id,
    string Sku,
    string Name,
    int CurrentStock,
    int ReorderLevel
);
```

---

### 5.2 Query & Handler

```csharp
// InventoryManagement.Application/Dashboard/Queries/GetDashboardSummaryQuery.cs
namespace InventoryManagement.Application.Dashboard.Queries;

using InventoryManagement.Application.Common;

public sealed record GetDashboardSummaryQuery : IQuery<DashboardSummaryDto>;

// InventoryManagement.Application/Dashboard/Handlers/GetDashboardSummaryHandler.cs
public sealed class GetDashboardSummaryHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;

    public GetDashboardSummaryHandler(
        IProductRepository productRepository,
        IStockMovementRepository movementRepository)
    {
        _productRepository = productRepository;
        _movementRepository = movementRepository;
    }

    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery query, CancellationToken ct)
    {
        // Get all active products with calculated stock in single query
        var products = await _productRepository.GetActiveWithStockAsync(ct);
        
        var lowStockProducts = products
            .Where(p => p.CurrentStock <= p.ReorderLevel)
            .Select(p => new LowStockProductDto(p.Id, p.Sku, p.Name, p.CurrentStock, p.ReorderLevel))
            .ToList();

        return new DashboardSummaryDto(
            TotalActiveSkus: products.Count,
            LowStockCount: lowStockProducts.Count,
            LowStockProducts: lowStockProducts
        );
    }
}
```

---

## 6. Repository Interfaces

```csharp
// InventoryManagement.Application/Interfaces/IProductRepository.cs
namespace InventoryManagement.Application.Interfaces;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Domain.Entities;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken ct);
    Task<Product?> GetBySkuAsync(string sku, CancellationToken ct);
    Task<PagedResult<ProductListItemDto>> GetPagedAsync(ProductListQuery query, CancellationToken ct);
    Task<List<ProductWithStockDto>> GetActiveWithStockAsync(CancellationToken ct);
    Task AddAsync(Product product, CancellationToken ct);
    void Update(Product product);
    void AttachWithOriginalRowVersion(Product product, byte[] rowVersion);
}

// InventoryManagement.Application/Interfaces/IStockMovementRepository.cs
public interface IStockMovementRepository
{
    Task<List<StockMovement>> GetByProductIdAsync(int productId, CancellationToken ct);
    Task<int> GetCurrentStockAsync(int productId, CancellationToken ct);
    Task<PagedResult<StockMovementDto>> GetPagedByProductIdAsync(int productId, int pageNumber, int pageSize, CancellationToken ct);
    Task AddAsync(StockMovement movement, CancellationToken ct);
}

// InventoryManagement.Application/Interfaces/IUnitOfWork.cs
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
    Task BeginTransactionAsync(CancellationToken ct);
    Task CommitTransactionAsync(CancellationToken ct);
    Task RollbackTransactionAsync(CancellationToken ct);
}
```

---

### 6.1 Supporting DTO for Repository

```csharp
// InventoryManagement.Application/Products/DTOs/ProductWithStockDto.cs
namespace InventoryManagement.Application.Products.DTOs;

public sealed record ProductWithStockDto(
    int Id,
    string Sku,
    string Name,
    int ReorderLevel,
    int CurrentStock
);
```

---

## 7. FluentValidation Validators

```csharp
// InventoryManagement.Application/Validators/CreateProductRequestValidator.cs
namespace InventoryManagement.Application.Validators;

using FluentValidation;
using InventoryManagement.Application.Products.DTOs;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("SKU is required")
            .MaximumLength(50).WithMessage("SKU must not exceed 50 characters")
            .Matches(@"^[A-Z0-9\-]+$").WithMessage("SKU can only contain uppercase letters, numbers, and hyphens");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

        RuleFor(x => x.ReorderLevel)
            .GreaterThanOrEqualTo(0).WithMessage("Reorder level cannot be negative");
    }
}

// InventoryManagement.Application/Validators/UpdateProductRequestValidator.cs
public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Invalid product ID");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

        RuleFor(x => x.ReorderLevel)
            .GreaterThanOrEqualTo(0).WithMessage("Reorder level cannot be negative");

        RuleFor(x => x.RowVersion)
            .NotNull().WithMessage("Concurrency token is required");
    }
}

// InventoryManagement.Application/Validators/RecordStockMovementRequestValidator.cs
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
```

---

## 8. Mapping Extensions

```csharp
// InventoryManagement.Application/Mapping/MappingExtensions.cs
namespace InventoryManagement.Application.Mapping;

using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;

public static class MappingExtensions
{
    public static ProductListItemDto ToListItemDto(this Product product, int currentStock)
    {
        return new ProductListItemDto(
            product.Id,
            product.Sku,
            product.Name,
            currentStock,
            product.ReorderLevel,
            product.IsActive,
            currentStock <= product.ReorderLevel
        );
    }

    public static StockMovementDto ToDto(this StockMovement movement)
    {
        return new StockMovementDto(
            movement.Id,
            movement.Type,
            movement.Quantity,
            movement.Note,
            movement.CreatedUtc
        );
    }
}
```

---

## 9. Dependency Injection

```csharp
// InventoryManagement.Application/DependencyInjection.cs
namespace InventoryManagement.Application;

using FluentValidation;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.Products.Handlers;
using InventoryManagement.Application.StockMovements.Handlers;
using InventoryManagement.Application.Dashboard.Handlers;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Validators
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Handlers - Commands
        services.AddScoped<CreateProductHandler>();
        services.AddScoped<UpdateProductHandler>();
        services.AddScoped<DeactivateProductHandler>();
        services.AddScoped<RecordStockMovementHandler>();

        // Handlers - Queries
        services.AddScoped<GetProductsHandler>();
        services.AddScoped<GetProductDetailsHandler>();
        services.AddScoped<GetMovementHistoryHandler>();
        services.AddScoped<GetDashboardSummaryHandler>();

        // Interfaces (forward declared - implementations in Infrastructure)
        // These are registered in Infrastructure.DependencyInjection

        return services;
    }
}
```

---

## 10. Application Layer Conventions

| Convention | Description |
|------------|-------------|
| **Handler naming** | `{UseCase}Handler` with single `Handle` method |
| **Command/Query suffix** | Commands end with `Command`, Queries end with `Query` |
| **DTO suffix** | Requests end with `Request`, Responses end with `Dto` |
| **Result return** | All handlers return `Result<T>` or `Result` for commands; DTOs for queries |
| **CancellationToken** | Every async method accepts `CancellationToken` |
| **Validation** | FluentValidation validators for all write DTOs |
| **Logging** | Structured logging in handlers for business events |
| **Transactions** | Explicit `BeginTransaction`/`Commit`/`Rollback` via `IUnitOfWork` for write operations |
| **Mapping** | Explicit extension methods, no AutoMapper |

---

## 11. Next Steps

1. **Document 05**: Concurrency Design (detailed transaction workflow)
2. **Document 06**: UI/UX Specification
3. **Document 07**: Implementation Plan

---

*This document defines the complete Application layer. All handlers, DTOs, validators, and interfaces must be implemented as specified.*