# 08 - Interview Preparation Guide

## Inventory Management System — Technical Interview Reference

**Purpose**: Comprehensive guide to explain and defend every architectural and implementation decision.

---

## 1. Clean Architecture

### Q: Why Clean Architecture? Why 4 projects?

**Answer**: Clean Architecture enforces **dependency inversion** — the domain layer has zero external dependencies. The four projects map to layers:

| Project | Layer | Responsibility | Depends On |
|---------|-------|----------------|------------|
| Domain | Enterprise Business Rules | Entities, enums, invariants, domain exceptions | Nothing |
| Application | Application Business Rules | Use cases, DTOs, interfaces, validators | Domain only |
| Infrastructure | Frameworks & Drivers | EF Core, repositories, migrations, SQL Server | Domain + Application |
| Web | Interface Adapters | MVC controllers, ViewModels, Razor Views | Application + Infrastructure |

**Key rule**: Dependencies point inward. Domain doesn't know about EF Core, Web, or Application. Application defines interfaces (IProductRepository) that Infrastructure implements.

### Q: What is dependency inversion? How is it used here?

**Answer**: High-level modules (Application) shouldn't depend on low-level modules (Infrastructure). Both should depend on abstractions.

```csharp
// Application defines the abstraction
public interface IProductRepository { Task<Product?> GetByIdAsync(int id, ...); }

// Infrastructure implements it
public class ProductRepository : IProductRepository { ... }

// Web/Composition root wires them
services.AddScoped<IProductRepository, ProductRepository>();
```

This allows:
- Unit testing Application handlers with mock repositories
- Swapping Infrastructure (e.g., SQL Server → PostgreSQL) without touching Application
- Domain remains pure and framework-agnostic

---

## 2. CQRS-lite & DTO Separation

### Q: Why separate read/write DTOs? Why not one DTO per entity?

**Answer**: Read and write operations have different requirements:

| Aspect | Write DTOs (Requests) | Read DTOs (Responses) |
|--------|----------------------|----------------------|
| Validation | FluentValidation rules | None needed |
| Fields | Only what user can submit | Computed fields (CurrentStock, IsLowStock) |
| Concurrency | RowVersion for updates | Not needed |
| Security | Excludes internal IDs | Includes display-ready data |

**Example**: `CreateProductRequest` has SKU, Name, Description, ReorderLevel. `ProductDetailsDto` adds CurrentStock, IsLowStock, MovementHistory, CreatedUtc — computed server-side, never user-editable.

### Q: Why not use MediatR or a full CQRS framework?

**Answer**: Assessment explicitly says *"Do not introduce MediatR or a CQRS framework. Use simple application services or focused use-case handlers."* Our handlers are simple classes with one `Handle` method — no framework overhead, easy to understand and test.

---

## 3. Repository Pattern & Unit of Work

### Q: Why Repository pattern? Why not use DbContext directly in handlers?

**Answer**: 
- **Abstraction**: Handlers depend on `IProductRepository`, not `DbContext`. Enables unit testing with mocks.
- **Encapsulation**: Query logic (pagination, sorting, search) lives in repository, not scattered in handlers.
- **Testability**: Can mock `IProductRepository` for fast unit tests without database.

### Q: What does Unit of Work add? Why not just call `SaveChangesAsync`?

**Answer**: Unit of Work manages **transaction scope** across multiple repositories:

```csharp
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
    Task BeginTransactionAsync(CancellationToken ct);   // Explicit transaction
    Task CommitTransactionAsync(CancellationToken ct);
    Task RollbackTransactionAsync(CancellationToken ct);
}
```

Critical for concurrency: the stock check, movement insert, and Product revision update **must be atomic**. `BeginTransaction`/`Commit`/`Rollback` wraps them in one SQL transaction.

---

## 4. Entity Framework Core

### Q: How did you configure the entities? Fluent API vs Data Annotations?

**Answer**: **Fluent API only** — in `Infrastructure/Persistence/Configurations/`. Keeps Domain clean (no EF Core attributes). Key configurations:

```csharp
// Product
builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(); // SQL Server timestamp
builder.HasIndex(p => p.Sku).IsUnique(); // Unique SKU
builder.HasCheckConstraint("CK_Products_ReorderLevel", "[ReorderLevel] >= 0");
builder.HasMany(p => p.Movements).WithOne().OnDelete(DeleteBehavior.NoAction); // Prevent cascade delete

// StockMovement
builder.Property(m => m.Type).HasConversion<byte>(); // Enum as tinyint
builder.HasIndex(m => new { m.ProductId, m.CreatedUtc }); // History queries
builder.HasCheckConstraint("CK_StockMovements_Quantity", "[Quantity] > 0");
```

### Q: How do you calculate CurrentStock efficiently?

**Answer**: EF Core projection with database-side aggregation:

```csharp
// In repository - translates to SQL SUM(CASE WHEN Type=1 THEN Qty ELSE -Qty END)
var currentStock = await _context.StockMovements
    .Where(m => m.ProductId == productId)
    .SumAsync(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity, ct);
```

No N+1 queries. Single round-trip. For product list with stock, we use a `Select` projection that EF Core translates to a single query with subquery/join.

---

## 5. Optimistic Concurrency

### Q: Explain the concurrency problem and your solution.

**Answer**: **The Problem**: Stock is derived from movements. Two users see stock=10. Both request Out (7 and 6). Without protection, both succeed → stock = -3.

**Our Solution**: Dual-token optimistic concurrency on `Product`:

| Token | Source | Purpose |
|-------|--------|---------|
| `RowVersion` (byte[]) | SQL Server `timestamp` | Detects ANY concurrent modification |
| `StockRevision` (int) | Application-managed | Forces Product row update on every movement |

**Why both?** Inserting a `StockMovement` doesn't touch `Product`. Without `StockRevision`, `RowVersion` never changes → no conflict detected. Incrementing `StockRevision` forces an `UPDATE Product SET StockRevision = StockRevision + 1`, which generates a new `RowVersion`.

### Q: Walk me through the transaction workflow.

```csharp
await _unitOfWork.BeginTransactionAsync(ct);  // 1. Start TX

var product = await _repo.GetByIdAsync(id, ct); // 2. Load (tracked with RowVersion)
var currentStock = await _movementRepo.GetCurrentStockAsync(id, ct); // 3. Fresh read IN TX

if (Out && qty > currentStock) { Rollback; return "Insufficient stock"; }

var movement = StockMovement.Create(...);
await _movementRepo.AddAsync(movement, ct);     // 4. Insert movement
product.IncrementStockRevision();               // 5. Force Product update
_repo.Update(product);

await _unitOfWork.SaveChangesAsync(ct);         // 6. EF checks RowVersion
await _unitOfWork.CommitTransactionAsync(ct);   // 7. Commit
```

**On `DbUpdateConcurrencyException`**:
1. Rollback (removes the movement we just inserted)
2. Re-read fresh stock from DB
3. Return: *"Another user updated this product. Latest stock: X units."*

### Q: Why not use pessimistic locking (SELECT FOR UPDATE)?

**Answer**: 
- Pessimistic locking holds locks, reduces concurrency, risks deadlocks
- Optimistic concurrency is sufficient for this workload
- Works across scaled instances (database-native, not in-memory)
- Assessment asks for *"Optimistic-concurrency handling (row version)"*

### Q: Why not use in-memory `SemaphoreSlim` or `lock`?

**Answer**: Only works in a **single process**. Fails with multiple app instances (containers, load balancer). Database-native `ROWVERSION` works everywhere.

---

## 6. Race Condition Testing

### Q: How did you test concurrency?

**Answer**: **Real SQL Server integration tests** (not EF Core InMemory — it doesn't support RowVersion or real transactions). Test scenarios:

```csharp
[Fact] async Task TwoSimultaneousStockOut_OnlyOneSucceeds()
[Fact] async Task SimultaneousInAndOut_BothSucceedOnRetry()
[Fact] async Task TwoSimultaneousIn_BothSucceedOnRetry()
[Fact] async Task FailedValidation_NoOrphanedMovement()
[Fact] async Task ConcurrencyConflict_ReturnsFreshStockInMessage()
```

**Synchronization**: Used `Barrier` to fire requests simultaneously, not `Thread.Sleep` (flaky).

---

## 7. Derived Stock (No CurrentStock Column)

### Q: Why is stock derived? Why not store CurrentStock on Product?

**Answer**: Assessment requirement: *"Stock level is never edited directly. It is derived from a log of stock movements. This is how real inventory systems avoid 'someone typed the wrong number' bugs."*

**Benefits**:
- **Audit trail**: Every change is a recorded movement (who, when, why)
- **No drift**: Impossible for stored stock to disagree with movements
- **Corrections**: Use compensating movements (new In/Out), never edit history

---

## 8. Soft Delete (IsActive)

### Q: Why soft delete instead of hard delete?

**Answer**: 
- **Preserves history**: Movements remain for audit/compliance
- **Referential integrity**: FK from StockMovements to Products with `ON DELETE NO ACTION`
- **Reversible**: Product can be reactivated
- **Assessment requirement**: *"For removing a product, prefer a soft deactivate (IsActive) over a hard delete — and explain your reasoning in the README."*

---

## 9. Async/Await

### Q: Why is everything async? Any pitfalls avoided?

**Answer**: 
- **Database I/O is async**: `await _context.SaveChangesAsync(ct)`, `await _repo.GetByIdAsync(id, ct)`
- **CancellationToken** passed through entire call chain
- **No blocking**: Never use `.Result`, `.Wait()`, `Thread.Sleep()`
- **EF Core async**: All LINQ queries use `ToListAsync`, `CountAsync`, `SumAsync`, `FirstOrDefaultAsync`

---

## 10. Validation

### Q: FluentValidation vs Data Annotations?

**Answer**: FluentValidation:
- Separated from models (clean Domain)
- Complex rules (SKU pattern, cross-field)
- Testable validators
- Automatic DI registration: `services.AddValidatorsFromAssembly(...)`

**Server-side mandatory**, client-side enhancement only.

---

## 11. Result Pattern

### Q: Why `Result<T>` instead of throwing exceptions?

**Answer**: Exceptions for **exceptional** cases (bugs, infrastructure failures). Business failures (duplicate SKU, insufficient stock) are **expected** — model them as return values:

```csharp
public Result<int> Handle(CreateProductCommand cmd) 
{
    if (await _repo.Exists(cmd.Sku)) 
        return Result<int>.Failure("SKU already exists");
    
    var product = new Product(...);
    await _repo.Add(product);
    return Result<int>.Success(product.Id);
}
```

Benefits: Explicit, testable, no try/catch for control flow, works with `DbUpdateConcurrencyException` catch.

---

## 12. Logging (Serilog)

### Q: What do you log and why structured?

**Answer**: Structured logging with correlation IDs:
```csharp
_logger.LogInformation("Stock {Type} recorded: Product {ProductId}, Qty {Qty}, NewStock {NewStock}",
    request.Type, productId, request.Quantity, newStock);
```

**Logged events**: Product created/updated/deactivated, Stock In/Out, Insufficient stock, Concurrency conflicts, Errors.

**Properties**: ProductId, SKU, MovementType, Quantity, OperationResult — queryable in log aggregation.

---

## 13. UI/UX Decisions

### Q: Why MVC + Razor + Bootstrap 5? Not Blazor/React?

**Answer**: Assessment: *"No SPA required. A Blazor front end is fine if that's your strength, but it earns no bonus over a clean Razor UI. Please keep everything within the .NET 10 ecosystem — no separate JavaScript-framework front end."*

Bootstrap 5: Responsive, accessible, no build step, professional look with custom CSS variables.

### Q: How did you handle responsive tables?

**Answer**: 
- Desktop: Full table with sorting/pagination
- Mobile: Card-based layout (CSS media queries hide table, show cards)
- Horizontal scroll fallback for intermediate sizes

---

## 14. Trade-offs & Limitations

### Q: What would you improve with more time?

**Answer** (from README):
1. **Authentication/Authorization** (roles: admin, warehouse clerk)
2. **Multi-warehouse** support with location tracking
3. **Purchase/Sales order** integration
4. **Reporting dashboard** with charts
5. **Automated notifications** for low stock
6. **REST API** for external integrations
7. **CSV export** of movement history (stretch goal not selected)
8. **API endpoint** for stock JSON (stretch goal not selected)

### Q: Known limitations?

- Single-tenant, no auth
- No multi-warehouse
- LocalDB only (not production-ready SQL Server config)
- Movement notes limited to 500 chars

---

## 15. Key Files to Reference in Interview

| Concept | File |
|---------|------|
| Domain entities | `src/Domain/Entities/Product.cs`, `StockMovement.cs` |
| Concurrency handler | `src/Application/StockMovements/Handlers/RecordStockMovementHandler.cs` |
| Unit of Work | `src/Infrastructure/Persistence/UnitOfWork.cs` |
| Repository | `src/Infrastructure/Persistence/Repositories/ProductRepository.cs` |
| EF Config | `src/Infrastructure/Persistence/Configurations/ProductConfiguration.cs` |
| Dashboard query | `src/Application/Dashboard/Handlers/GetDashboardSummaryHandler.cs` |
| Product list query | `src/Infrastructure/Persistence/Repositories/ProductRepository.cs` (GetPagedAsync) |
| Razor Views | `src/Web/Views/Products/Index.cshtml`, `Details.cshtml` |
| CSS | `src/Web/wwwroot/css/site.css` |
| Unit tests | `tests/UnitTests/Domain/ProductTests.cs` |
| Integration tests | `tests/IntegrationTests/ConcurrencyTests.cs` |

---

## Quick Answers Cheat Sheet

| Question | One-Line Answer |
|----------|-----------------|
| Why 4 projects? | Clean Architecture — dependency inversion, testability, separation of concerns |
| Why derived stock? | Audit trail, prevents "wrong number" bugs, compensating movements for corrections |
| Why RowVersion + StockRevision? | RowVersion detects conflicts; StockRevision forces Product update on movement insert |
| Why explicit transaction? | Atomic check-validate-insert-update; prevents race conditions |
| Why soft delete? | Preserves movement history, referential integrity, reversible |
| Why Result pattern? | Expected business failures as values, not exceptions; explicit and testable |
| Why FluentValidation? | Separated from domain, complex rules, testable, DI integration |
| Why async everywhere? | Non-blocking I/O, scalability, CancellationToken propagation |
| How test concurrency? | Real SQL Server + Barrier synchronization, 5 integration test scenarios |
| Trade-offs? | No auth, no multi-warehouse, LocalDB — documented as future improvements |

---

*This guide covers all major architectural decisions. Be ready to open relevant files and walk through the code.*