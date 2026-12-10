# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

.NET 9 ASP.NET Core MVC inventory app (DevExcel assessment): products + immutable stock-movement log. Current stock is **never stored** — it is derived as `SUM(In) - SUM(Out)` over `StockMovements` (`StockMovementRepository.GetCurrentStockAsync`). Products are soft-deactivated (`IsActive`), never deleted, to preserve audit history. Design docs live in `docs/01-*.md` … `07-*.md`; `README.md` is a short user-facing setup/run doc.

## Commands

Prereqs: .NET 9 SDK (pinned by `global.json`: `9.0.100`, `rollForward: latestFeature`) and SQL Server LocalDB. Connection string `DefaultConnection` is in `src/InventoryManagement.Web/appsettings.json` (`(localdb)\MSSQLLocalDB`, db `InventoryManagementDb`).

```bash
dotnet restore
dotnet build InventoryManagement.sln          # warnings are errors (see below)
dotnet run --project src/InventoryManagement.Web/InventoryManagement.Web.csproj
# -> https://localhost:54954 (launchSettings.json); default route is Dashboard/Index

# Tests
dotnet test                                    # whole solution
dotnet test tests/InventoryManagement.UnitTests/
dotnet test tests/InventoryManagement.UnitTests/ --filter CreateProductRequestValidatorTests
dotnet test tests/InventoryManagement.UnitTests/ --filter "FullyQualifiedName~RecordStockMovementHandlerTests.Handle_OutMovement_ExceedsStock_ReturnsFailure"
```

There is no separate lint/format config (no `.editorconfig`); `Directory.Build.props` sets `TreatWarningsAsErrors=true`, `Nullable=enable`, `ImplicitUsings=enable` for all projects, so a build that warns fails. `CS1591` (missing XML docs) is suppressed via `NoWarn`. On Windows, stop a running Web instance before building — it locks the Web project's output DLLs (`MSB3026`/`MSB3027` copy errors).

### Database / EF Core

`Program.cs` runs `Database.Migrate()` + `DatabaseSeeder.SeedAsync()` on every startup (seeder is idempotent — no-ops if any product exists, seeds 8 products + 16 movements). So `database update` is only needed after adding a migration if you want to apply it without running the app.

Migrations live in `src/InventoryManagement.Infrastructure/Migrations/` (note: `Persistence/Migrations/` is an empty leftover directory — do not put migrations there). No local-tools manifest; `dotnet-ef` 9.x must be installed globally.

```bash
# from solution root -- startup project supplies appsettings/connection string
dotnet ef migrations add <Name> \
  --project src/InventoryManagement.Infrastructure/InventoryManagement.Infrastructure.csproj \
  --startup-project src/InventoryManagement.Web/InventoryManagement.Web.csproj
dotnet ef database update \
  --project src/InventoryManagement.Infrastructure/InventoryManagement.Infrastructure.csproj \
  --startup-project src/InventoryManagement.Web/InventoryManagement.Web.csproj
```

`DesignTimeDbContextFactory` (in Infrastructure/Persistence) reads `appsettings.json` from the **current directory** with a hardcoded LocalDB fallback — run EF commands from a directory where that resolves, or rely on the startup project.

## Architecture

Clean Architecture, 4 projects, dependencies pointing inward only:

```
InventoryManagement.Web            MVC controllers, ViewModels, Razor views, Program.cs
        |  \
        v   v
InventoryManagement.Infrastructure  EF Core, repositories, UnitOfWork, seeder, migrations
        ^
        |
InventoryManagement.Application    handlers (CQRS-lite), DTOs, validators, repo/UoW interfaces
        ^
        |
InventoryManagement.Domain         Product, StockMovement, MovementType, domain exceptions (framework-free)
```

- **No MediatR / mediator.** CQRS-lite is manual: each use case is a concrete handler class with `Handle(CommandOrQuery, CancellationToken) -> Task<Result<T>>`, injected directly into controllers. New handlers must be registered in `Application/DependencyInjection.cs` (`AddApplication()`); Infrastructure services in `Infrastructure/DependencyInjection.cs` (`AddInfrastructure()`). `Program.cs` calls both.
- **Result pattern, not exceptions, for expected failures:** `Application/Common/Result.cs` (`Result` / `Result<T>` with `IsSuccess`, `Error`, `Errors`). Handlers return `Result.Failure(...)`; controllers check `IsSuccess`, then surface via `TempData["Error"/"Success"]` or `ModelState.AddModelError`. Domain invariants still throw `ArgumentException`/`InvalidOperationException` inside entities.
- **Feature slicing in Application:** `Products/`, `StockMovements/`, `Dashboard/`, each with `Commands/`, `Queries/`, `Handlers/`, `DTOs/`. A use case = Request DTO (record) + Command/Query wrapper + Handler + (optionally) FluentValidation validator in `Validators/`. Entity→DTO mapping is hand-written in `Application/Mapping/MappingExtensions.cs`. Paged reads use `Common/PagedResult<T>` / `ProductListQuery`.
- **Repositories + Unit of Work:** interfaces in `Application/Interfaces/` (`IProductRepository`, `IStockMovementRepository`, `IUnitOfWork`); implementations in `Infrastructure/Persistence/Repositories/` over `ApplicationDbContext`. EF config is Fluent API in `Persistence/Configurations/` (applied via `ApplyConfigurationsFromAssembly`), including unique index on `Product.Sku`, check constraints (`ReorderLevel >= 0`, `Quantity > 0`, `Type IN (1,2)`), and `ROWVERSION` concurrency tokens on both entities.
- **Web layer:** controllers (`DashboardController`, `ProductsController` — stock movements are recorded from the product Details page, there is no StockMovements controller; `Views/StockMovements/` is empty) depend on concrete handlers + ViewModels (`Web/ViewModels/...`). Global filters in `Program.cs`: `ValidationFilter` (only short-circuits `[ApiController]` actions with JSON 400; for MVC actions it deliberately no-ops and lets the action re-render with ModelState errors) and `AutoValidateAntiforgeryTokenAttribute`. Serilog via `appsettings.json` (console + rolling file `logs/inventory-.log`).

### Domain invariants (Domain layer)

- `Product`: private setters + private EF ctor; SKU normalized `Trim().ToUpperInvariant()` (uniqueness is case-insensitive); `StockRevision` starts at 1; `UpdateDetails`/`Deactivate` throw if inactive; `IsBelowReorderLevel(stock)` is `stock <= ReorderLevel`.
- `StockMovement`: created only via `StockMovement.Create(...)` factory; `Quantity > 0`; `StockDelta` = `+Quantity` for `In`, `-Quantity` for `Out` (`MovementType` stored as byte). Movements are immutable — corrections are new compensating movements, never edits.

### Concurrency — the critical path

`RecordStockMovementHandler` is the heart of the assessment and must not be "simplified". Two simultaneous Stock Outs must not both succeed. The mechanism, in order:

1. `IUnitOfWork.BeginTransactionAsync()` — explicit DB transaction (never an in-memory lock).
2. Load product tracked (for its `RowVersion`), compute current stock **fresh inside the transaction**, validate `Out` quantity.
3. Insert the `StockMovement`, then `Product.IncrementStockRevision()` + `Update(product)`. This step is essential: inserting a movement alone does not touch the `Product` row, so `RowVersion` would not change and no conflict would be detected. Bumping `StockRevision` forces a Product update → new `ROWVERSION`.
4. `SaveChangesAsync` — EF checks `RowVersion`; commit on success.
5. On `DbUpdateConcurrencyException`: rollback (`UnitOfWork.RollbackTransactionAsync` also `ChangeTracker.Clear()`), recompute fresh stock, return `Result.Failure` telling the user the latest available stock. Generic exceptions roll back and return a generic failure — no orphaned movements.

`UpdateProductHandler`/`ActivateProductHandler`/`DeactivateProductHandler` use the same token via `IProductRepository.AttachWithOriginalRowVersion(product, rowVersion)` (the `RowVersion` round-trips through a hidden form field; it originates from `Product.RowVersion` → `ProductDetailsDto.RowVersion` → the Edit/Details views — never substitute an empty array, which makes EF's `WHERE RowVersion = ...` match zero rows and produces a false "modified by another user" conflict). `AttachWithOriginalRowVersion` ignores a null/empty token and keeps the tracked entity's original value. Reactivation via Edit must call `Activate()` **before** `UpdateDetails()`, which throws for inactive products.

## Testing

xUnit + FluentAssertions (+ Moq in unit tests). Unit tests cover domain entities, the three FluentValidation validators (instantiated directly), and `RecordStockMovementHandler` with mocked repositories/UoW.

Known discrepancies between docs and reality — trust the code:

- `tests/InventoryManagement.IntegrationTests/` contains **only a .csproj, zero test files** (it references Testcontainers.MsSql/Mvc.Testing but nothing uses them). The concurrency integration scenarios described in `AI_NOTES.md`/`docs/` do not exist in the repo. `dotnet test` on it runs no tests.
- `InventoryManagement.UnitTests.csproj` has `<Compile Remove="Domain\ProductTests.cs" />`, so the domain tests in that file (Product + StockMovement tests) are **excluded from the build** despite existing on disk.
- FluentValidation validators are registered (`AddValidatorsFromAssembly`) and unit-tested, but **nothing invokes them at runtime** — handlers don't call validators and there's no validation pipeline behavior. Runtime input validation is ViewModel data annotations (`ModelState`) plus handler/domain guards. Wiring validators into handlers/controllers is an open gap, not an established pattern.

## Conventions worth following

- Add a use case end-to-end following the existing slice: DTO record → Command/Query → Handler returning `Result<T>` → register handler in `AddApplication()` → controller action mapping ViewModel ↔ DTO at the edge (controllers never touch repositories/DbContext).
- Keep Domain and Application free of EF Core / ASP.NET dependencies (they reference only `Microsoft.EntityFrameworkCore` abstractions in Application for `DbUpdateConcurrencyException`, and logging abstractions). Infrastructure owns SQL Server specifics.
- Async all the way with `CancellationToken` threaded from controller → handler → repository.
- New EF config goes in `Persistence/Configurations/`; schema changes need a migration in `Infrastructure/Migrations/` and will be applied automatically on next app startup.

## Out of scope (by design)

No auth, single-tenant, no multi-warehouse, no REST API, no CSV export. Stock levels are always derived; do not add a stock column or a setter that mutates movements.
