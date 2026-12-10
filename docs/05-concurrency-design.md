# 05 - Concurrency Design

## Inventory Management System

**Document Version:** 1.0  
**Date:** 2026-12-09  
**Status:** Phase 1 - Concurrency Design  

---

## 1. The Concurrency Problem

### 1.1 Scenario from Assessment

> "Assume current stock is 10. Two users simultaneously request:
> - User A: Stock Out 7
> - User B: Stock Out 6
> Both must not succeed. The final stock must never become negative."

### 1.2 Why This Is Hard

Stock is **derived** from `StockMovements`:
```
CurrentStock = SUM(In) - SUM(Out)
```

- There is no `CurrentStock` column on `Product` to lock
- Inserting a `StockMovement` doesn't automatically update `Product`
- Standard optimistic concurrency on `Product` alone is **insufficient**
- Two concurrent "Out" requests can both read the same stock (10), both pass validation, both insert movements → stock becomes -3

### 1.3 Required Solution

Per the master prompt (Part 8):
1. **RowVersion** on `Product` (SQL Server `timestamp`)
2. **StockRevision** (application-managed integer, incremented on every movement)
3. **Explicit transaction** covering: stock check → movement insert → Product revision increment
4. **EF Core RowVersion check** on `SaveChangesAsync`
5. **Friendly conflict message** with fresh stock value

---

## 2. Concurrency Token Design

### 2.1 Product Entity Properties

```csharp
public class Product
{
    // ... other properties ...
    
    // Application-managed revision counter
    // Incremented on EVERY successful stock movement (In or Out)
    public int StockRevision { get; private set; } = 1;
    
    // SQL Server-generated ROWVERSION (timestamp)
    // 8-byte binary, automatically updated on ANY row modification
    public byte[]? RowVersion { get; private set; }
}
```

### 2.2 StockMovement Entity Properties

```csharp
public class StockMovement
{
    // ... other properties ...
    
    // Also has RowVersion for completeness (SG-002)
    public byte[]? RowVersion { get; private set; }
}
```

### 2.3 Why Both RowVersion AND StockRevision?

| Aspect | RowVersion | StockRevision |
|--------|------------|---------------|
| **Source** | SQL Server (automatic) | Application (manual) |
| **Trigger** | ANY row update | Only on stock movement |
| **Purpose** | Detect ANY concurrent modification | Force Product row update when movement added |
| **Scope** | Full row protection | Business-logic-level versioning |

**Critical Insight**: Without `StockRevision`, inserting a `StockMovement` doesn't touch the `Product` row, so `RowVersion` never changes. Two concurrent movements would both succeed because neither modifies `Product`.

By incrementing `StockRevision`, we **force** a `Product` row update, which causes SQL Server to generate a new `RowVersion`. EF Core then detects conflicts on `SaveChangesAsync`.

---

## 3. Transaction Workflow

### 3.1 Complete Flow for RecordStockMovement

```
┌─────────────────────────────────────────────────────────────────────┐
│                    RecordStockMovementHandler                       │
└─────────────────────────────────────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│  1. await _unitOfWork.BeginTransactionAsync(ct)                     │
│     └─> Begins explicit SQL transaction (READ COMMITTED)            │
└─────────────────────────────────────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│  2. Load Product with RowVersion                                     │
│     var product = await _productRepository.GetByIdAsync(id, ct)     │
│     └─> EF Core tracks entity with original RowVersion              │
└─────────────────────────────────────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│  3. Calculate Current Stock (fresh read within transaction)         │
│     var currentStock = await _movementRepository.GetCurrentStockAsync│
│         (productId, ct)                                             │
│     └─> SELECT SUM(CASE WHEN Type=In THEN Qty ELSE -Qty END)        │
│         FROM StockMovements WHERE ProductId = @id                   │
└─────────────────────────────────────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│  4. Validate Business Rules                                         │
│     if (Type == Out && Quantity > currentStock)                     │
│         → Rollback, return "Insufficient stock: X available"        │
└─────────────────────────────────────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│  5. Create StockMovement                                             │
│     var movement = StockMovement.Create(productId, type, qty, note) │
│     await _movementRepository.AddAsync(movement, ct)                │
└─────────────────────────────────────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│  6. Increment Product.StockRevision                                  │
│     product.IncrementStockRevision()  // StockRevision++, UpdatedUtc│
│     _productRepository.Update(product)                              │
└─────────────────────────────────────────────────────────────────────┘
                                │
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│  7. await _unitOfWork.SaveChangesAsync(ct)                          │
│     └─> EF Core generates UPDATE for Product with WHERE RowVersion  │
│         = @originalRowVersion                                       │
│         If 0 rows affected → DbUpdateConcurrencyException           │
└─────────────────────────────────────────────────────────────────────┘
                                │
              ┌─────────────────┴─────────────────┐
              ▼                                   ▼
     ┌─────────────────────┐             ┌─────────────────────┐
     │ SUCCESS (1+ rows)   │             │ CONCURRENCY CONFLICT│
     └─────────────────────┘             └─────────────────────┘
              │                                   │
              ▼                                   ▼
     ┌─────────────────────┐             ┌─────────────────────┐
     │ 8. CommitTransaction│             │ RollbackTransaction │
     │    Return Success   │             │ Recalculate Stock   │
     └─────────────────────┘             │ Return Conflict Msg │
                                         └─────────────────────┘
```

---

## 4. Implementation Details

### 4.1 Unit of Work with Explicit Transactions

```csharp
// InventoryManagement.Infrastructure/Persistence/UnitOfWork.cs
namespace InventoryManagement.Infrastructure.Persistence;

using InventoryManagement.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _transaction;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct)
    {
        return await _context.SaveChangesAsync(ct);
    }

    public async Task BeginTransactionAsync(CancellationToken ct)
    {
        if (_transaction != null)
            throw new InvalidOperationException("Transaction already started");

        _transaction = await _context.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitTransactionAsync(CancellationToken ct)
    {
        if (_transaction == null)
            throw new InvalidOperationException("No transaction to commit");

        await _transaction.CommitAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken ct)
    {
        if (_transaction == null)
            return; // No-op if no transaction

        await _transaction.RollbackAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;

        // Clear change tracker to avoid stale state
        _context.ChangeTracker.Clear();
    }
}
```

---

### 4.2 Repository Attach with Original RowVersion

```csharp
// InventoryManagement.Infrastructure/Persistence/Repositories/ProductRepository.cs
public void AttachWithOriginalRowVersion(Product product, byte[] rowVersion)
{
    var entry = _context.Entry(product);
    
    if (entry.State == EntityState.Detached)
    {
        _context.Products.Attach(product);
        entry = _context.Entry(product);
    }

    // Set the original RowVersion so EF Core uses it in WHERE clause
    entry.Property("RowVersion").OriginalValue = rowVersion;
    entry.State = EntityState.Modified;
}
```

---

### 4.3 Complete Handler with Concurrency Handling

```csharp
// InventoryManagement.Application/StockMovements/Handlers/RecordStockMovementHandler.cs
public sealed class RecordStockMovementHandler
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RecordStockMovementHandler> _logger;

    public async Task<Result<StockMovementDto>> Handle(RecordStockMovementCommand command, CancellationToken ct)
    {
        var request = command.Request;
        var productId = request.ProductId;

        // 1. Begin explicit transaction
        await _unitOfWork.BeginTransactionAsync(ct);

        try
        {
            // 2. Load product (tracked by EF Core with RowVersion)
            var product = await _productRepository.GetByIdAsync(productId, ct);
            if (product is null)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return Result<StockMovementDto>.Failure($"Product {productId} not found.");
            }

            if (!product.IsActive)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return Result<StockMovementDto>.Failure("Cannot record movements for a deactivated product.");
            }

            // 3. Calculate CURRENT stock within transaction (fresh read)
            var currentStock = await _movementRepository.GetCurrentStockAsync(productId, ct);

            // 4. Validate: Out movement cannot exceed available stock
            if (request.Type == MovementType.Out && request.Quantity > currentStock)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                _logger.LogWarning("Insufficient stock: Product {ProductId}, Available {Available}, Requested {Requested}",
                    productId, currentStock, request.Quantity);
                return Result<StockMovementDto>.Failure(
                    $"Insufficient stock. Only {currentStock} units available. Requested: {request.Quantity}.");
            }

            // 5. Create movement
            var movement = StockMovement.Create(productId, request.Type, request.Quantity, request.Note);
            await _movementRepository.AddAsync(movement, ct);

            // 6. Increment StockRevision (forces Product row update → new RowVersion)
            product.IncrementStockRevision();
            _productRepository.Update(product);

            // 7. SaveChanges - EF Core checks RowVersion
            await _unitOfWork.SaveChangesAsync(ct);

            // 8. Commit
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
            _logger.LogError(ex, "Error recording stock movement for Product {ProductId}", productId);
            return Result<StockMovementDto>.Failure("An unexpected error occurred. Please try again.");
        }
    }
}
```

---

## 5. Race Condition Scenarios

### 5.1 Scenario 1: Two Simultaneous Stock Out (The Critical Test)

**Initial State**: Product has 10 units (10 In movements, 0 Out)

```
Timeline:
─────────────────────────────────────────────────────────────────────►

User A                                    User B
─────────────────────────────────────────────────────────────────────►
1. Begin Txn
2. Load Product (RV=0x0001)
3. GetStock() → 10
4. Validate Out 7 ≤ 10 ✓
5. Insert Movement(Out, 7)
6. Increment StockRevision (1→2)
7. SaveChanges() 
   → UPDATE Product SET StockRevision=2 WHERE RowVersion=0x0001
   → 1 row affected ✓
8. Commit Txn
                                            1. Begin Txn
                                            2. Load Product (RV=0x0001) ← STALE!
                                            3. GetStock() → 10 (stale read)
                                            4. Validate Out 6 ≤ 10 ✓
                                            5. Insert Movement(Out, 6)
                                            6. Increment StockRevision (1→2)
                                            7. SaveChanges()
                                               → UPDATE Product SET StockRevision=2 WHERE RowVersion=0x0001
                                               → 0 rows affected! ← CONFLICT
                                            8. DbUpdateConcurrencyException
                                            9. Rollback (movement deleted)
                                            10. GetStock() → 3 (fresh)
                                            11. Return: "Latest stock is 3 units"

Result: ✅ Only User A succeeds. Stock = 3. User B gets friendly conflict message.
```

---

### 5.2 Scenario 2: Simultaneous Stock In and Stock Out

```
Initial: Stock = 10

User A (Out 5)                          User B (In 20)
─────────────────────────────────────────────────────────────►
1. Begin Txn
2. Load Product (RV=0x0001)
3. GetStock() → 10
4. Validate Out 5 ≤ 10 ✓
5. Insert Movement(Out, 5)
6. StockRevision 1→2
7. SaveChanges() → 1 row ✓
8. Commit
                                            1. Begin Txn
                                            2. Load Product (RV=0x0001) ← STALE
                                            3. GetStock() → 10
                                            4. Insert Movement(In, 20)
                                            5. StockRevision 1→2
                                            6. SaveChanges() → 0 rows ← CONFLICT
                                            7. Rollback
                                            8. GetStock() → 5
                                            9. Return conflict: "Latest stock is 5"

Result: ✅ User A succeeds (stock=5). User B conflicts, retries with stock=5 → succeeds (stock=25).
```

---

### 5.3 Scenario 3: Two Simultaneous Stock In

```
Initial: Stock = 10

User A (In 5)                           User B (In 3)
─────────────────────────────────────────────────────────────►
1. Begin Txn
2. Load Product (RV=0x0001)
3. GetStock() → 10
4. Insert Movement(In, 5)
5. StockRevision 1→2
6. SaveChanges() → 1 row ✓
7. Commit
                                            1. Begin Txn
                                            2. Load Product (RV=0x0001) ← STALE
                                            3. GetStock() → 10
                                            4. Insert Movement(In, 3)
                                            5. StockRevision 1→2
                                            6. SaveChanges() → 0 rows ← CONFLICT
                                            7. Rollback
                                            8. GetStock() → 15
                                            9. Return conflict: "Latest stock is 15"

Result: ✅ User A succeeds (stock=15). User B conflicts, retries → succeeds (stock=18).
```

---

### 5.4 Scenario 4: RowVersion Conflict on Product Edit (Non-Stock)

```
User A edits Product (name change)      User B edits Product (reorder level change)
──────────────────────────────────────────────────────────────────────────────►
1. Load Product (RV=0x0005)
2. Update Name
3. SaveChanges() → 1 row ✓
                                            1. Load Product (RV=0x0005) ← STALE
                                            2. Update ReorderLevel
                                            3. SaveChanges() → 0 rows ← CONFLICT
                                            4. Catch DbUpdateConcurrencyException
                                            5. Return: "Modified by another user"

Result: ✅ Standard optimistic concurrency works for non-stock edits too.
```

---

## 6. Why This Works (Correctness Argument)

### 6.1 The Key Invariant

> **At most one transaction can successfully increment `StockRevision` for a given `Product` RowVersion.**

Proof:
1. Transaction T1 loads Product with RowVersion = RV₁
2. Transaction T2 loads Product with RowVersion = RV₁ (same)
3. T1 increments StockRevision, SaveChanges → UPDATE ... WHERE RowVersion = RV₁
   - If T1 commits first: 1 row updated, RowVersion becomes RV₂
   - T2 SaveChanges: UPDATE ... WHERE RowVersion = RV₁ → 0 rows (RV₁ no longer exists)
   - T2 throws DbUpdateConcurrencyException
4. If T2 commits first: symmetric argument

### 6.2 Stock Check Is Protected Because

The stock check (`GetCurrentStockAsync`) and the `StockRevision` increment happen **in the same transaction**:
- Both see the same database state (isolation: READ COMMITTED)
- If another transaction commits between check and SaveChanges, the RowVersion changes
- Our SaveChanges fails → we rollback → no partial movement inserted

### 6.3 No Phantom Reads Problem

We don't need SERIALIZABLE isolation because:
- We're not preventing new movements from being added by others
- We're preventing **our** movement from committing based on stale data
- RowVersion acts as a **validation token**: "Has anything changed since I read?"

---

## 7. Error Handling & User Experience

### 7.1 Conflict Message Format

```
"Another user has updated this product's stock. 
 The latest available stock is {freshStock} units. 
 Please review and try again."
```

**Why include fresh stock?** User can immediately decide: "Oh, only 3 left, I'll reduce my Out quantity" or "Stock increased, I'll retry."

### 7.2 Controller Handling

```csharp
// InventoryManagement.Web/Controllers/ProductsController.cs
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> RecordMovement(RecordMovementViewModel vm, CancellationToken ct)
{
    var command = new RecordStockMovementCommand(new RecordStockMovementRequest(
        vm.ProductId, vm.Type, vm.Quantity, vm.Note));

    var result = await _handler.Handle(command, ct);

    if (result.IsSuccess)
    {
        TempData["Success"] = "Stock movement recorded successfully.";
        return RedirectToAction(nameof(Details), new { id = vm.ProductId });
    }

    // Concurrency conflict or business validation failure
    ModelState.AddModelError("", result.Error!);
    var details = await _detailsHandler.Handle(new GetProductDetailsQuery(vm.ProductId), ct);
    return View("Details", details.Value); // Re-render with error
}
```

### 7.3 View Display

```html
<!-- Views/Products/Details.cshtml - Error display -->
@if (!ViewData.ModelState.IsValid)
{
    <div class="alert alert-warning alert-dismissible fade show" role="alert">
        <strong>@ModelState[""].Errors.First().ErrorMessage</strong>
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    </div>
}
```

---

## 8. Testing Strategy

### 8.1 Unit Tests (Application Layer)

```csharp
// Tests for RecordStockMovementHandler
[Fact]
public async Task Handle_OutExceedsStock_ReturnsFailure()
{
    // Arrange: product with stock=5
    // Act: request Out 10
    // Assert: Failure with "Only 5 units available"
}

[Fact]
public async Task Handle_OutAtExactStock_Succeeds()
{
    // Arrange: product with stock=5
    // Act: request Out 5
    // Assert: Success, new stock = 0
}

[Fact]
public async Task Handle_InMovement_SucceedsAndIncrementsRevision()
{
    // Arrange
    // Act: request In 10
    // Assert: Success, StockRevision incremented
}
```

---

### 8.2 Integration Tests (Real SQL Server)

```csharp
// InventoryManagement.IntegrationTests/ConcurrencyTests.cs
public class StockConcurrencyTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    [Fact]
    public async Task TwoSimultaneousStockOut_OnlyOneSucceeds()
    {
        // Arrange: Create product with stock=10
        var productId = await CreateProductWithStockAsync(10);

        // Act: Fire two concurrent Out requests
        var taskA = _handler.Handle(new RecordStockMovementCommand(
            new RecordStockMovementRequest(productId, MovementType.Out, 7, null)), CancellationToken.None);
        var taskB = _handler.Handle(new RecordStockMovementCommand(
            new RecordStockMovementRequest(productId, MovementType.Out, 6, null)), CancellationToken.None);

        var results = await Task.WhenAll(taskA, taskB);

        // Assert: Exactly one succeeds, one fails with conflict
        var successCount = results.Count(r => r.IsSuccess);
        var conflictCount = results.Count(r => !r.IsSuccess && r.Error!.Contains("latest available stock"));

        Assert.Equal(1, successCount);
        Assert.Equal(1, conflictCount);

        // Verify final stock
        var finalStock = await GetCurrentStockAsync(productId);
        Assert.Equal(3, finalStock); // 10 - 7 = 3 (or 10 - 6 = 4, depending on winner)
    }

    [Fact]
    public async Task FailedTransaction_NoOrphanedMovement()
    {
        // Arrange: product with stock=5
        var productId = await CreateProductWithStockAsync(5);

        // Act: Try Out 10 (will fail validation)
        var result = await _handler.Handle(new RecordStockMovementCommand(
            new RecordStockMovementRequest(productId, MovementType.Out, 10, null)), CancellationToken.None);

        // Assert: Failure, no movement inserted
        Assert.False(result.IsSuccess);
        var movements = await GetMovementsAsync(productId);
        Assert.Empty(movements.Where(m => m.Quantity == 10));
    }

    [Fact]
    public async Task ConcurrentInAndOut_BothEventuallySucceedOnRetry()
    {
        // Arrange: stock=10
        var productId = await CreateProductWithStockAsync(10);

        // Act: Simultaneous Out 5 and In 20
        var taskOut = _handler.Handle(new RecordStockMovementCommand(
            new RecordStockMovementRequest(productId, MovementType.Out, 5, null)), CancellationToken.None);
        var taskIn = _handler.Handle(new RecordStockMovementCommand(
            new RecordStockMovementRequest(productId, MovementType.In, 20, null)), CancellationToken.None);

        var results = await Task.WhenAll(taskOut, taskIn);

        // One succeeds, one conflicts
        var success = results.First(r => r.IsSuccess);
        var conflict = results.First(r => !r.IsSuccess);

        // Retry the conflicted one
        var retryResult = await _handler.Handle(new RecordStockMovementCommand(
            new RecordStockMovementRequest(productId, 
                conflict.Error!.Contains("Out") ? MovementType.Out : MovementType.In, 
                conflict.Error!.Contains("Out") ? 5 : 20, null)), CancellationToken.None);

        Assert.True(retryResult.IsSuccess);

        // Final stock should reflect both operations
        var finalStock = await GetCurrentStockAsync(productId);
        Assert.Equal(25, finalStock); // 10 - 5 + 20 = 25
    }
}
```

---

### 8.3 Test Synchronization

```csharp
// Helper for controlled concurrency testing
public static class ConcurrencyTestHelpers
{
    // Use barriers to synchronize test threads at exact points
    public static async Task<(TResult, TResult)> RunConcurrently<TResult>(
        Func<CancellationToken, Task<TResult>> action1,
        Func<CancellationToken, Task<TResult>> action2)
    {
        var barrier = new Barrier(2);
        var cts = new CancellationTokenSource();

        var task1 = Task.Run(async () => 
        {
            barrier.SignalAndWait(); // Wait for both to be ready
            return await action1(cts.Token);
        });

        var task2 = Task.Run(async () => 
        {
            barrier.SignalAndWait(); // Wait for both to be ready
            return await action2(cts.Token);
        });

        return (await task1, await task2);
    }
}
```

---

## 9. Configuration & Tuning

### 9.1 Transaction Isolation Level

```csharp
// Default: READ COMMITTED (SQL Server default)
// Sufficient because RowVersion provides the concurrency check
// No need for SERIALIZABLE or REPEATABLE READ
```

**Why READ COMMITTED is sufficient:**
- RowVersion check happens at UPDATE time (statement-level)
- We don't need to prevent phantoms - we detect them via RowVersion
- Lower isolation = better concurrency, less blocking

---

### 9.2 Connection String Settings

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=InventoryManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true;Connect Timeout=30"
  }
}
```

- `MultipleActiveResultSets=true` - needed for concurrent queries in tests
- `Connect Timeout=30` - reasonable default

---

## 10. What NOT To Do

| Anti-Pattern | Why It's Wrong |
|--------------|----------------|
| `lock (product)` or `SemaphoreSlim` | Only works in single process; fails with multiple app instances |
| `Thread.Sleep` in tests | Flaky; doesn't guarantee race condition |
| Read stock → validate → insert WITHOUT transaction | Race window between read and insert |
| Only RowVersion on Product, no StockRevision | Movement insert doesn't update Product → RowVersion unchanged → no conflict detection |
| Retry with stale stock value | Will fail again or cause negative stock |
| Catch `DbUpdateConcurrencyException` and retry automatically | Business decision needed: user may want to change quantity |
| Use EF Core InMemory for concurrency tests | InMemory doesn't support RowVersion or real transactions |

---

## 11. Summary

### Concurrency Design Checklist

- [ ] `Product` has `RowVersion` (byte[]) + `StockRevision` (int)
- [ ] `StockMovement` has `RowVersion` (byte[])
- [ ] `RecordStockMovementHandler` uses explicit transaction
- [ ] Stock calculated fresh within transaction (`GetCurrentStockAsync`)
- [ ] Validation uses fresh stock value
- [ ] `StockRevision` incremented on EVERY movement (In and Out)
- [ ] `SaveChangesAsync` called with tracked entity (RowVersion checked)
- [ ] `DbUpdateConcurrencyException` caught → rollback → fresh stock → friendly message
- [ ] No partial movements left after rollback (transaction ensures atomicity)
- [ ] Integration tests verify all 4 race condition scenarios with real SQL Server

---

## 12. Next Steps

1. **Document 06**: UI/UX Specification
2. **Document 07**: Implementation Plan

---

*This document defines the complete concurrency strategy. The implementation must follow this transaction workflow exactly.*