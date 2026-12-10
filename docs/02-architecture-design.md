# 02 - Architecture Design

## Inventory Management System

**Document Version:** 1.0  
**Date:** 2026-12-09  
**Status:** Phase 1 - Architecture Design  

---

## 1. Solution Overview

```
InventoryManagement.sln
│
├── src/
│   ├── InventoryManagement.Domain          # Project 1 - Core domain
│   ├── InventoryManagement.Application     # Project 2 - Use cases & interfaces
│   ├── InventoryManagement.Infrastructure  # Project 3 - EF Core & persistence
│   └── InventoryManagement.Web             # Project 4 - MVC presentation
│
├── tests/
│   ├── InventoryManagement.UnitTests
│   └── InventoryManagement.IntegrationTests
│
└── docs/
```

---

## 2. Four-Project Clean Architecture

### 2.1 Dependency Rule (Critical)

```
                    ┌─────────────────────┐
                    │   InventoryManagement.Web     │
                    │   (Controllers, Views, DI)    │
                    └──────────┬────────────┘
                               │ references
                               ▼
                    ┌─────────────────────┐
                    │ InventoryManagement.Application  │
                    │ (Use Cases, DTOs, Interfaces)    │
                    └──────────┬────────────┘
                               │ references
                               ▼
                    ┌─────────────────────┐
                    │  InventoryManagement.Domain     │
                    │   (Entities, Enums, Rules)      │
                    └─────────────────────┘
                               ▲
                               │ references
                    ┌──────────┴────────────┐
                    │ InventoryManagement.Infrastructure │
                    │   (EF Core, Repositories, Migrations) │
                    └─────────────────────┘
```

**Key Rule:** Dependencies point **inward**. Domain has zero external dependencies. Application depends only on Domain. Infrastructure implements Application interfaces. Web composes everything.

---

### 2.2 Project Responsibilities

| Project | Responsibility | Must NOT Reference |
|---------|---------------|-------------------|
| **Domain** | Entities, enums, business invariants, domain exceptions | EF Core, Infrastructure, Application, Web |
| **Application** | Use cases, DTOs, interfaces, validation, orchestration | Infrastructure, Web, EF Core |
| **Infrastructure** | DbContext, Fluent API configs, repositories, migrations, SQL Server | Web |
| **Web** | Controllers, ViewModels, Razor Views, DI composition, UI | (Composition root - references all) |

---

### 2.3 Project References

```xml
<!-- InventoryManagement.Application.csproj -->
<ProjectReference Include="..\InventoryManagement.Domain\InventoryManagement.Domain.csproj" />

<!-- InventoryManagement.Infrastructure.csproj -->
<ProjectReference Include="..\InventoryManagement.Domain\InventoryManagement.Domain.csproj" />
<ProjectReference Include="..\InventoryManagement.Application\InventoryManagement.Application.csproj" />

<!-- InventoryManagement.Web.csproj -->
<ProjectReference Include="..\InventoryManagement.Application\InventoryManagement.Application.csproj" />
<ProjectReference Include="..\InventoryManagement.Infrastructure\InventoryManagement.Infrastructure.csproj" />
```

---

## 3. Layer Details

### 3.1 Domain Layer (`InventoryManagement.Domain`)

```
InventoryManagement.Domain/
├── Entities/
│   ├── Product.cs
│   └── StockMovement.cs
├── Enums/
│   └── MovementType.cs
├── Exceptions/
│   ├── InsufficientStockException.cs
│   ├── DuplicateSkuException.cs
│   ├── ProductNotFoundException.cs
│   └── ConcurrencyConflictException.cs
└── Common/
    └── EntityBase.cs (optional - for audit fields)
```

**Characteristics:**
- Pure C# classes, no framework dependencies
- Encapsulate business invariants (e.g., `Quantity > 0`, `ReorderLevel >= 0`)
- Domain exceptions for business rule violations
- No data annotations for EF Core - configuration lives in Infrastructure

---

### 3.2 Application Layer (`InventoryManagement.Application`)

```
InventoryManagement.Application/
├── Interfaces/
│   ├── IProductRepository.cs
│   ├── IStockMovementRepository.cs
│   └── IUnitOfWork.cs
├── Products/
│   ├── Commands/
│   │   ├── CreateProductCommand.cs
│   │   ├── UpdateProductCommand.cs
│   │   └── DeactivateProductCommand.cs
│   ├── Queries/
│   │   ├── GetProductsQuery.cs
│   │   └── GetProductDetailsQuery.cs
│   └── DTOs/
│       ├── CreateProductRequest.cs
│       ├── UpdateProductRequest.cs
│       ├── ProductListItemDto.cs
│       └── ProductDetailsDto.cs
├── StockMovements/
│   ├── Commands/
│   │   └── RecordStockMovementCommand.cs
│   ├── Queries/
│   │   └── GetMovementHistoryQuery.cs
│   └── DTOs/
│       ├── RecordStockMovementRequest.cs
│       └── StockMovementDto.cs
├── Dashboard/
│   ├── Queries/
│   │   └── GetDashboardSummaryQuery.cs
│   └── DTOs/
│       └── DashboardSummaryDto.cs
├── Common/
│   ├── PagedResult.cs
│   ├── Result.cs (or Result<T>)
│   └── ProductListQuery.cs
├── Validators/
│   ├── CreateProductRequestValidator.cs
│   ├── UpdateProductRequestValidator.cs
│   └── RecordStockMovementRequestValidator.cs
├── DependencyInjection.cs
└── Mapping/
    └── MappingExtensions.cs (manual mapping extensions)
```

**Key Principles:**
- **CQRS-lite**: Separate command and query types (no MediatR)
- **DTO separation**: Distinct read/write DTOs per use case
- **Interfaces in Application**: Repositories and UoW defined here, implemented in Infrastructure
- **Validation**: FluentValidation validators for all write DTOs
- **Results**: `Result<T>` pattern for error handling without exceptions for expected failures

---

### 3.3 Infrastructure Layer (`InventoryManagement.Infrastructure`)

```
InventoryManagement.Infrastructure/
├── Persistence/
│   ├── Configurations/
│   │   ├── ProductConfiguration.cs
│   │   └── StockMovementConfiguration.cs
│   ├── Repositories/
│   │   ├── ProductRepository.cs
│   │   └── StockMovementRepository.cs
│   ├── Migrations/ (generated by EF Core)
│   ├── ApplicationDbContext.cs
│   └── DesignTimeDbContextFactory.cs (for EF Core tools)
├── Services/
│   ├── ConcurrencyService.cs (or similar for sp_getapplock)
│   └── LoggingService.cs (optional Serilog config)
├── DependencyInjection.cs
└── Seed/
    └── DatabaseSeeder.cs
```

---

### 3.4 Web Layer (`InventoryManagement.Web`)

```
InventoryManagement.Web/
├── Controllers/
│   ├── DashboardController.cs
│   ├── ProductsController.cs
│   └── StockMovementsController.cs (or actions in ProductsController)
├── ViewModels/
│   ├── Dashboard/
│   │   └── DashboardViewModel.cs
│   ├── Products/
│   │   ├── ProductListViewModel.cs
│   │   ├── ProductDetailsViewModel.cs
│   │   ├── CreateProductViewModel.cs
│   │   └── EditProductViewModel.cs
│   └── StockMovements/
│       └── RecordMovementViewModel.cs
├── Views/
│   ├── Dashboard/
│   │   └── Index.cshtml
│   ├── Products/
│   │   ├── Index.cshtml
│   │   ├── Details.cshtml
│   │   ├── Create.cshtml
│   │   └── Edit.cshtml
│   └── Shared/
│       ├── _Layout.cshtml
│       ├── _Sidebar.cshtml
│       ├── _Header.cshtml
│       ├── _ValidationScriptsPartial.cshtml
│       └── _StatusMessage.cshtml
├── wwwroot/
│   ├── css/
│   │   ├── site.css
│   │   └── dashboard.css
│   ├── js/
│   │   ├── site.js
│   │   └── validation.js
│   └── lib/ (Bootstrap 5 via LibMan or CDN)
├── Filters/
│   ├── ValidationFilter.cs
│   └── ConcurrencyExceptionFilter.cs
├── Extensions/
│   └── ServiceCollectionExtensions.cs
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
└── appsettings.Testing.json
```

---

## 4. Dependency Injection Strategy

### 4.1 Service Registration Extensions

```csharp
// InventoryManagement.Application.DependencyInjection
public static IServiceCollection AddApplication(this IServiceCollection services)
{
    services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
    services.AddScoped<IProductRepository, ProductRepository>(); // Forward declared
    services.AddScoped<IStockMovementRepository, StockMovementRepository>();
    services.AddScoped<IUnitOfWork, UnitOfWork>();
    services.AddScoped<CreateProductHandler>();
    services.AddScoped<UpdateProductHandler>();
    services.AddScoped<DeactivateProductHandler>();
    services.AddScoped<GetProductsHandler>();
    services.AddScoped<GetProductDetailsHandler>();
    services.AddScoped<RecordStockMovementHandler>();
    services.AddScoped<GetMovementHistoryHandler>();
    services.AddScoped<GetDashboardSummaryHandler>();
    return services;
}

// InventoryManagement.Infrastructure.DependencyInjection
public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
{
    services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(config.GetConnectionString("DefaultConnection")));
    services.AddScoped<IProductRepository, ProductRepository>();
    services.AddScoped<IStockMovementRepository, StockMovementRepository>();
    services.AddScoped<IUnitOfWork, UnitOfWork>();
    return services;
}

// InventoryManagement.Web.Program.cs
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllersWithViews();
```

### 4.2 Lifetime Guidelines

| Service Type | Lifetime | Reason |
|-------------|----------|--------|
| `ApplicationDbContext` | Scoped | Per-request database context |
| Repositories | Scoped | Share same DbContext instance |
| `IUnitOfWork` | Scoped | Same scope as DbContext |
| Use-case handlers | Scoped | Lightweight, per-request |
| Validators | Transient | Stateless |
| Controllers | Transient | MVC default |

---

## 5. Key Architectural Patterns

### 5.1 Result Pattern (Error Handling)

```csharp
public class Result
{
    public bool IsSuccess { get; }
    public string Error { get; }
    public static Result Success() => new Result(true, null);
    public static Result Failure(string error) => new Result(false, error);
}

public class Result<T> : Result
{
    public T Value { get; }
    public static Result<T> Success(T value) => new Result<T>(value);
    public static new Result<T> Failure(string error) => new Result<T>(error);
}
```

Used in Application layer instead of throwing exceptions for expected business failures.

### 5.2 Repository Pattern

```csharp
// Application interface
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken ct);
    Task<Product?> GetBySkuAsync(string sku, CancellationToken ct);
    Task<PagedResult<ProductListItemDto>> GetPagedAsync(ProductListQuery query, CancellationToken ct);
    Task AddAsync(Product product, CancellationToken ct);
    void Update(Product product);
    // No Delete - soft deactivate only
}

// Infrastructure implementation uses EF Core
```

### 5.3 Unit of Work

```csharp
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
    Task BeginTransactionAsync(CancellationToken ct);
    Task CommitTransactionAsync(CancellationToken ct);
    Task RollbackTransactionAsync(CancellationToken ct);
}
```

Wraps `DbContext.SaveChangesAsync` and explicit transaction management for concurrency.

---

## 6. Cross-Cutting Concerns

### 6.1 Validation Pipeline

```
HTTP Request
    │
    ▼
[Controller Action]
    │
    ├──► FluentValidation (Request DTO)
    │       │
    │       ├── Valid ──► Handler.ExecuteAsync()
    │       │
    │       └── Invalid ──► Result.Failure(validationErrors)
    │
    ▼
[Response: View/Redirect/JSON]
```

### 6.2 Concurrency Handling Pipeline

```
RecordStockMovementHandler
    │
    ▼
Begin Transaction
    │
    ▼
Load Product (with RowVersion)
    │
    ▼
Calculate Current Stock (SQL aggregation)
    │
    ▼
Validate Business Rules
    │
    ▼
Create StockMovement
    │
    ▼
Increment Product.StockRevision
    │
    ▼
SaveChanges (EF Core checks RowVersion)
    │
    ├── Success ──► Commit ──► Result.Success()
    │
    └── DbUpdateConcurrencyException ──► Rollback ──► Result.Failure(conflictMessage)
```

### 6.3 Structured Logging

Using `Serilog` with `ILogger<T>`:
- Correlation IDs via middleware
- Structured properties: `ProductId`, `SKU`, `MovementType`, `Quantity`, `OperationResult`
- Log levels: Information (success), Warning (business failures), Error (exceptions)

---

## 7. Configuration

### 7.1 Connection Strings

```json
// appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=InventoryManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    }
  },
  "Serilog": {
    "Using": ["Serilog.Sinks.Console", "Serilog.Sinks.File"],
    "MinimumLevel": "Information",
    "WriteTo": [
      { "Name": "Console" },
      { "Name": "File", "Args": { "path": "logs/inventory-.log", "rollingInterval": "Day" } }
    ],
    "Enrich": ["FromLogContext", "WithThreadId", "WithProcessId"]
  }
}
```

### 7.2 Development vs Production

- `appsettings.Development.json`: Detailed EF Core logging, developer exception page
- `appsettings.Testing.json`: In-memory or separate LocalDB instance for tests

---

## 8. Architectural Decisions Summary

| Decision | Rationale |
|----------|-----------|
| Four-project Clean Architecture | Required by assessment; ensures separation of concerns |
| No MediatR/CQRS framework | Assessment says "Do not introduce MediatR"; simple handlers suffice |
| Result<T> pattern | Avoids exceptions for expected business failures; testable |
| FluentValidation | Assessment requirement; separates validation from business logic |
| Manual DTO mapping | No AutoMapper without justification; explicit is clearer |
| `sp_getapplock` + RowVersion | Handles race conditions across scaled instances; DB-native |
| Soft delete (IsActive) | Assessment requirement; preserves audit trail |
| Dashboard as landing page | Stretch goal SG-004; makes sense as entry point |
| Structured logging (Serilog) | Stretch goal SG-003; correlation IDs for debugging |

---

## 9. Project Structure Visualization

```
src/
├── InventoryManagement.Domain
│   ├── Entities/
│   │   ├── Product.cs
│   │   └── StockMovement.cs
│   ├── Enums/
│   │   └── MovementType.cs
│   └── Exceptions/
│       ├── InsufficientStockException.cs
│       ├── DuplicateSkuException.cs
│       ├── ProductNotFoundException.cs
│       └── ConcurrencyConflictException.cs
│
├── InventoryManagement.Application
│   ├── Interfaces/
│   │   ├── IProductRepository.cs
│   │   ├── IStockMovementRepository.cs
│   │   └── IUnitOfWork.cs
│   ├── Products/
│   │   ├── Commands/
│   │   ├── Queries/
│   │   └── DTOs/
│   ├── StockMovements/
│   │   ├── Commands/
│   │   ├── Queries/
│   │   └── DTOs/
│   ├── Dashboard/
│   │   ├── Queries/
│   │   └── DTOs/
│   ├── Common/
│   │   ├── Result.cs
│   │   ├── PagedResult.cs
│   │   └── ProductListQuery.cs
│   ├── Validators/
│   ├── DependencyInjection.cs
│   └── Mapping/
│
├── InventoryManagement.Infrastructure
│   ├── Persistence/
│   │   ├── Configurations/
│   │   ├── Repositories/
│   │   ├── Migrations/
│   │   ├── ApplicationDbContext.cs
│   │   └── DesignTimeDbContextFactory.cs
│   ├── Services/
│   │   └── ConcurrencyService.cs
│   ├── Seed/
│   │   └── DatabaseSeeder.cs
│   └── DependencyInjection.cs
│
└── InventoryManagement.Web
    ├── Controllers/
    ├── ViewModels/
    ├── Views/
    ├── wwwroot/
    ├── Filters/
    ├── Extensions/
    ├── Program.cs
    └── appsettings*.json
```

---

## 10. Next Steps

1. **Document 03**: Domain and Database Design (entities, EF Core configs, migrations)
2. **Document 04**: Application Design (use cases, DTOs, validators, handlers)
3. **Document 05**: Concurrency Design (detailed transaction workflow, race condition scenarios)
4. **Document 06**: UI/UX Specification (Razor Views, Bootstrap 5, responsive design)
5. **Document 07**: Implementation Plan (phase-by-phase with verification)

---

*This document establishes the architectural foundation. All subsequent design documents and implementation must adhere to these patterns and dependency rules.*