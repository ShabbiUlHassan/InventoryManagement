# 07 - Implementation Plan

## Inventory Management System

**Document Version:** 1.0  
**Date:** 2026-12-09  
**Status:** Phase 1 - Implementation Plan  

---

## 1. Phase Overview

| Phase | Name | Duration | Deliverable |
|-------|------|----------|-------------|
| 1 | **Design & Documentation** | Complete | 7 design documents |
| 2 | **Solution Setup** | 30 min | Building solution with 4 projects + tests |
| 3 | **Domain Layer** | 45 min | Entities, enums, exceptions, unit tests |
| 4 | **Infrastructure Layer** | 60 min | DbContext, configurations, repositories, migrations, seed |
| 5 | **Application Layer** | 90 min | DTOs, handlers, validators, interfaces, DI |
| 6 | **Concurrency Implementation** | 60 min | Transaction workflow, RowVersion, StockRevision, integration tests |
| 7 | **MVC & Web Setup** | 45 min | Controllers, ViewModels, DI, routing, error handling |
| 8 | **Frontend (Razor Views)** | 90 min | Layout, 5 screens, responsive, validation, accessibility |
| 9 | **Stretch Goals** | 45 min | Dashboard, pagination, sorting, audit fields, logging |
| 10 | **Testing & Verification** | 60 min | Unit tests, integration tests, concurrency tests, full build |
| 11 | **Documentation & Review** | 30 min | README, AI_NOTES, interview prep, Git history |

**Total Estimated Time:** ~6.5 hours (matches assessment target)

---

## 2. Detailed Phase Tasks

### Phase 2: Solution Setup

| Task | Description | Verification |
|------|-------------|--------------|
| 2.1 | Create `InventoryManagement.sln` | `dotnet sln list` shows 4 projects |
| 2.2 | Create 4 class library projects | Projects build individually |
| 2.3 | Create 2 test projects (xUnit) | `dotnet test` runs (0 tests pass) |
| 2.4 | Set project references per architecture | No circular dependencies |
| 2.5 | Install NuGet packages | All packages restore |
| 2.6 | Create `Directory.Build.props` | Common settings applied |
| 2.7 | Create `global.json` for .NET 10 | `dotnet --version` shows 10.x |
| 2.8 | Initialize Git repository | `git log --oneline` shows initial commit |

**NuGet Packages by Project:**

| Project | Packages |
|---------|----------|
| **Domain** | (none - pure .NET) |
| **Application** | `FluentValidation`, `FluentValidation.DependencyInjectionExtensions`, `Microsoft.Extensions.Logging.Abstractions` |
| **Infrastructure** | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Tools`, `Microsoft.Extensions.Configuration`, `Microsoft.Extensions.Configuration.Json`, `Serilog`, `Serilog.AspNetCore`, `Serilog.Sinks.Console`, `Serilog.Sinks.File` |
| **Web** | `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.VisualStudio.Web.CodeGeneration.Design` |
| **UnitTests** | `xunit`, `xunit.runner.visualstudio`, `FluentAssertions`, `Moq`, `Microsoft.NET.Test.Sdk` |
| **IntegrationTests** | `xunit`, `xunit.runner.visualstudio`, `FluentAssertions`, `Microsoft.NET.Test.Sdk`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.MsSql` (optional) |

**Directory.Build.props:**
```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>
</Project>
```

---

### Phase 3: Domain Layer

| Task | Description | Verification |
|------|-------------|--------------|
| 3.1 | Create `MovementType` enum | Compiles |
| 3.2 | Create `Product` entity with invariants | Unit tests pass |
| 3.3 | Create `StockMovement` entity with factory | Unit tests pass |
| 3.4 | Create domain exceptions | Compiles |
| 3.5 | Write unit tests for domain logic | `dotnet test` - all domain tests pass |

**Unit Tests Required:**
- `Product_Create_ValidInput_Succeeds`
- `Product_Create_EmptySku_Throws`
- `Product_Create_EmptyName_Throws`
- `Product_Create_NegativeReorderLevel_Throws`
- `Product_UpdateDetails_Valid_Succeeds`
- `Product_Deactivate_SetsIsActiveFalse`
- `Product_Deactivate_AlreadyInactive_Throws`
- `Product_IncrementStockRevision_Increments`
- `StockMovement_Create_ValidInput_Succeeds`
- `StockMovement_Create_ZeroQuantity_Throws`
- `StockMovement_Create_NegativeQuantity_Throws`
- `StockMovement_StockDelta_InReturnsPositive`
- `StockMovement_StockDelta_OutReturnsNegative`
- `Sku_Normalization_TrimsAndUppercases`

---

### Phase 4: Infrastructure Layer

| Task | Description | Verification |
|------|-------------|--------------|
| 4.1 | Create `ApplicationDbContext` | Compiles |
| 4.2 | Create `ProductConfiguration` (Fluent API) | Compiles |
| 4.3 | Create `StockMovementConfiguration` | Compiles |
| 4.4 | Create `ProductRepository` implementing `IProductRepository` | Compiles |
| 4.5 | Create `StockMovementRepository` implementing `IStockMovementRepository` | Compiles |
| 4.6 | Create `UnitOfWork` implementing `IUnitOfWork` | Compiles |
| 4.7 | Create `DesignTimeDbContextFactory` | EF Core CLI works |
| 4.8 | Create `DatabaseSeeder` | Seed data inserts correctly |
| 4.9 | Add initial migration | Migration file created |
| 4.10 | Run `dotnet ef database update` | Database created with tables |
| 4.11 | Verify seed data in SSMS/LocalDB | 8 products, 16 movements |
| 4.12 | Write integration tests for persistence | Tests pass |

**EF Core Commands:**
```bash
# From solution root
cd src/InventoryManagement.Infrastructure

dotnet ef migrations add InitialCreate \
  --project InventoryManagement.Infrastructure.csproj \
  --startup-project ../InventoryManagement.Web/InventoryManagement.Web.csproj \
  --output-dir Persistence/Migrations

dotnet ef database update \
  --project InventoryManagement.Infrastructure.csproj \
  --startup-project ../InventoryManagement.Web/InventoryManagement.Web.csproj
```

---

### Phase 5: Application Layer

| Task | Description | Verification |
|------|-------------|--------------|
| 5.1 | Create `Result` and `Result<T>` | Compiles |
| 5.2 | Create `PagedResult<T>` and `ProductListQuery` | Compiles |
| 5.3 | Create all DTOs (read/write separation) | Compiles |
| 5.4 | Create `IProductRepository`, `IStockMovementRepository`, `IUnitOfWork` | Compiles |
| 5.5 | Create FluentValidation validators (3) | Unit tests pass |
| 5.6 | Create `GetProductsHandler` | Unit test passes |
| 5.7 | Create `GetProductDetailsHandler` | Unit test passes |
| 5.8 | Create `CreateProductHandler` | Unit test passes |
| 5.9 | Create `UpdateProductHandler` | Unit test passes |
| 5.10 | Create `DeactivateProductHandler` | Unit test passes |
| 5.11 | Create `RecordStockMovementHandler` | Unit test passes |
| 5.12 | Create `GetMovementHistoryHandler` | Unit test passes |
| 5.13 | Create `GetDashboardSummaryHandler` | Unit test passes |
| 5.14 | Create mapping extensions | Compiles |
| 5.15 | Create `DependencyInjection.cs` | DI registration works |
| 5.16 | Write application layer unit tests | All handler tests pass |

**Key Unit Tests for Handlers:**
- `CreateProductHandler_DuplicateSku_ReturnsFailure`
- `CreateProductHandler_Valid_ReturnsSuccess`
- `UpdateProductHandler_NotFound_ReturnsFailure`
- `UpdateProductHandler_ConcurrencyConflict_ReturnsFailure`
- `DeactivateProductHandler_Valid_Succeeds`
- `RecordStockMovementHandler_InsufficientStock_ReturnsFailure`
- `RecordStockMovementHandler_OutAtExactStock_Succeeds`
- `RecordStockMovementHandler_InMovement_Succeeds`
- `RecordStockMovementHandler_InactiveProduct_ReturnsFailure`
- `GetProductsHandler_Pagination_ReturnsCorrectPage`
- `GetProductsHandler_Sorting_ReturnsSortedResults`
- `GetProductsHandler_Search_FiltersResults`
- `GetDashboardSummaryHandler_ReturnsCorrectCounts`

---

### Phase 6: Concurrency Implementation

| Task | Description | Verification |
|------|-------------|--------------|
| 6.1 | Verify `RowVersion` on both entities | Migration includes ROWVERSION |
| 6.2 | Verify `StockRevision` on Product | Migration includes column |
| 6.3 | Implement `UnitOfWork.BeginTransactionAsync` | Works with real SQL Server |
| 6.4 | Implement `ProductRepository.AttachWithOriginalRowVersion` | Sets OriginalValue correctly |
| 6.5 | Implement full `RecordStockMovementHandler` transaction workflow | Unit test passes |
| 6.6 | Handle `DbUpdateConcurrencyException` → rollback → fresh stock | Unit test passes |
| 6.7 | Write concurrency integration tests (real SQL Server) | All 4 scenarios pass |
| 6.8 | Test: Two simultaneous Out → only one succeeds | Integration test passes |
| 6.9 | Test: Simultaneous In and Out → both eventually succeed | Integration test passes |
| 6.10 | Test: Failed transaction leaves no orphaned movement | Integration test passes |
| 6.11 | Test: StockRevision increments on every movement | Integration test passes |

**Critical Integration Test Scenarios:**
```csharp
// Must use real SQL Server LocalDB - NOT InMemory
[Fact] async Task TwoSimultaneousStockOut_OnlyOneSucceeds()
[Fact] async Task SimultaneousInAndOut_BothSucceedOnRetry()
[Fact] async Task TwoSimultaneousIn_BothSucceedOnRetry()
[Fact] async Task FailedValidation_NoMovementInserted()
[Fact] async Task ConcurrencyConflict_ReturnsFreshStockInMessage()
[Fact] async Task StockRevision_IncrementsOnEverySuccessfulMovement()
```

---

### Phase 7: MVC & Web Setup

| Task | Description | Verification |
|------|-------------|--------------|
| 7.1 | Create `Program.cs` with DI composition | App starts |
| 7.2 | Configure `appsettings.json` | Connection string works |
| 7.3 | Configure Serilog | Structured logs appear |
| 7.4 | Add MVC with Razor Runtime Compilation | Views compile |
| 7.5 | Add Antiforgery token validation | POST actions protected |
| 7.6 | Add global error handling middleware | No YSOD |
| 7.7 | Create `DashboardController` | `/` returns view |
| 7.8 | Create `ProductsController` (Index, Details, Create, Edit) | All actions compile |
| 7.9 | Create ViewModels for all screens | Compile |
| 7.10 | Map handler results to ViewModels | Compile |

**Controller Actions:**
```csharp
// DashboardController
GET  /                    → Index()

// ProductsController
GET  /Products            → Index(query)
GET  /Products/Details/5  → Details(id)
GET  /Products/Create     → Create()
POST /Products/Create     → Create(vm)
GET  /Products/Edit/5     → Edit(id)
POST /Products/Edit/5     → Edit(vm)
POST /Products/Deactivate/5 → Deactivate(id, rowVersion)
POST /Products/RecordMovement → RecordMovement(vm)
```

---

### Phase 8: Frontend (Razor Views)

| Task | Description | Verification |
|------|-------------|--------------|
| 8.1 | Create `_Layout.cshtml` with sidebar | Renders correctly |
| 8.2 | Create `_Sidebar.cshtml` partial | Navigation works |
| 8.3 | Create `_Header.cshtml` partial | Header renders |
| 8.4 | Create `_ValidationScriptsPartial.cshtml` | Client validation works |
| 8.5 | Create `site.css` with variables, layout, components | Styles apply |
| 8.6 | Create `Dashboard/Index.cshtml` | Shows metrics + low stock |
| 8.7 | Create `Products/Index.cshtml` | Table + search + pagination + sort |
| 8.8 | Create `Products/Details.cshtml` | Info + stock + movement form + history |
| 8.9 | Create `Products/Create.cshtml` | Form + validation |
| 8.10 | Create `Products/Edit.cshtml` | Form + concurrency + deactivate |
| 8.11 | Create shared components (badges, empty state, toasts) | Reusable |
| 8.12 | Test responsive: desktop, tablet, mobile | All breakpoints work |
| 8.13 | Test accessibility: keyboard, screen reader, contrast | No major issues |
| 8.14 | Connect all forms to real backend | End-to-end works |

---

### Phase 9: Stretch Goals

| Task | Description | Verification |
|------|-------------|--------------|
| 9.1 | Dashboard: Total Active SKUs metric | Counts match DB |
| 9.2 | Dashboard: Low Stock Count metric | Counts match DB |
| 9.3 | Dashboard: Low Stock Products list | Shows correct products |
| 9.4 | Product List: Pagination (server-side) | Page navigation works |
| 9.5 | Product List: Sorting (server-side) | All columns sortable |
| 9.6 | Product List: Search (SKU + Name) | Filters correctly |
| 9.7 | Audit fields: CreatedUtc/UpdatedUtc on all entities | Timestamps populate |
| 9.8 | Structured logging: Serilog with correlation IDs | Logs show correlation |
| 9.9 | Logging: Product created/updated/deactivated | Logs appear |
| 9.10 | Logging: Stock In/Out recorded | Logs appear |
| 9.11 | Logging: Insufficient stock warnings | Logs appear |
| 9.12 | Logging: Concurrency conflicts | Logs appear |

---

### Phase 10: Testing & Verification

| Task | Description | Verification |
|------|-------------|--------------|
| 10.1 | Run all unit tests | `dotnet test` - all pass |
| 10.2 | Run all integration tests | `dotnet test` - all pass |
| 10.3 | Run concurrency integration tests | All 4+ scenarios pass |
| 10.4 | Build solution in Release | `dotnet build -c Release` succeeds |
| 10.5 | Run application manually | All 5 screens work |
| 10.6 | Test happy path: Create → View → In → Out → Edit → Deactivate | Works |
| 10.7 | Test error paths: Duplicate SKU, insufficient stock, concurrency | Friendly messages |
| 10.8 | Test responsive layout | Mobile/tablet/desktop OK |
| 10.9 | Verify Git history meaningful | `git log --oneline` shows ~11 commits |
| 10.10 | Verify no commented-out/dead code | Code review clean |

**Manual Test Checklist:**
- [ ] Dashboard loads with correct metrics
- [ ] Product list: search, sort, paginate, low-stock badges
- [ ] Create product: validation, duplicate SKU error, success
- [ ] Edit product: validation, concurrency conflict, save
- [ ] Product detail: stock calculation, movement history, In/Out forms
- [ ] Stock Out: insufficient stock error with available qty
- [ ] Stock Out: at exact stock succeeds, stock = 0
- [ ] Stock In: increases stock, revision increments
- [ ] Concurrency: two tabs, edit same product, second gets conflict
- [ ] Concurrency: two rapid Out requests, only one succeeds
- [ ] Deactivate: confirmation, hides from list, history preserved
- [ ] Reactivate: product returns to list

---

### Phase 11: Documentation & Review

| Task | Description | Verification |
|------|-------------|--------------|
| 11.1 | Create `README.md` | Complete per Part 18 |
| 11.2 | Create `AI_NOTES.md` | Honest AI usage documentation |
| 11.3 | Create `docs/08-interview-preparation.md` | All topics covered |
| 11.4 | Verify `.gitignore` excludes bin/obj | Clean repo |
| 11.5 | Final code review | No dead code, consistent style |
| 11.6 | Tag release | `git tag v1.0.0` |

---

## 3. Dependencies & Critical Path

```
Phase 2 (Setup)
    │
    ├── Phase 3 (Domain) ─────────────────────┐
    │                                          │
    ├── Phase 4 (Infrastructure) ◄────────────┤ (Domain entities)
    │                                          │
    ├── Phase 5 (Application) ◄───────────────┤ (Domain + Interfaces)
    │                                          │
    ├── Phase 6 (Concurrency) ◄───────────────┤ (Infrastructure + Application)
    │                                          │
    ├── Phase 7 (MVC Setup) ◄─────────────────┤ (Application + Infrastructure)
    │                                          │
    ├── Phase 8 (Frontend) ◄──────────────────┤ (MVC + Application)
    │                                          │
    ├── Phase 9 (Stretch) ◄───────────────────┤ (Frontend + Application)
    │                                          │
    ├── Phase 10 (Testing) ◄──────────────────┤ (All above)
    │                                          │
    └── Phase 11 (Docs) ◄─────────────────────┘ (All above)
```

**Critical Path:** 2 → 3 → 4 → 5 → 6 → 7 → 8 → 10 → 11

Phases 3-6 can partially overlap (different developers), but for solo work: sequential.

---

## 4. Git Commit Strategy

| Commit | Message | Phase |
|--------|---------|-------|
| 1 | `chore: initialize clean architecture solution` | 2 |
| 2 | `feat: add product and stock movement domain entities` | 3 |
| 3 | `feat: configure EF Core and SQL Server database` | 4 |
| 4 | `feat: implement product application use cases` | 5 |
| 5 | `feat: implement stock movement operations` | 5 |
| 6 | `feat: add optimistic stock concurrency` | 6 |
| 7 | `feat: implement MVC product management` | 7 |
| 8 | `feat: build responsive inventory dashboard` | 8 |
| 9 | `feat: add pagination sorting and structured logging` | 9 |
| 10 | `test: add stock calculation and concurrency tests` | 10 |
| 11 | `docs: add project setup and architecture documentation` | 11 |

**Branch Strategy:** Single `main` branch with incremental commits. No feature branches needed for this scope.

---

## 5. Verification Gates

### Gate 1: After Phase 4 (Infrastructure)
- [ ] `dotnet build` succeeds
- [ ] `dotnet ef database update` creates database
- [ ] Seed data visible in SSMS
- [ ] Basic repository integration tests pass

### Gate 2: After Phase 6 (Concurrency)
- [ ] All unit tests pass
- [ ] Concurrency integration tests pass (real SQL Server)
- [ ] No orphaned movements after rollback
- [ ] Stock never negative in concurrent scenarios

### Gate 3: After Phase 8 (Frontend)
- [ ] All 5 screens render without errors
- [ ] Forms submit and redirect correctly
- [ ] Validation messages display
- [ ] Responsive at all breakpoints

### Gate 4: After Phase 10 (Testing)
- [ ] Full test suite passes (`dotnet test`)
- [ ] Release build succeeds
- [ ] Manual E2E test checklist complete
- [ ] No console errors in browser

### Gate 5: Final (Phase 11)
- [ ] README complete and accurate
- [ ] AI_NOTES honest and complete
- [ ] Interview prep document comprehensive
- [ ] Git history meaningful (~11 commits)

---

## 6. Risk Mitigation

| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| EF Core translation of calculated stock fails | Medium | High | Test projection early; fallback to SQL view if needed |
| RowVersion concurrency not working as expected | Medium | High | Test with real SQL Server early (Phase 6 Gate 2) |
| Bootstrap 5 responsive issues | Low | Medium | Test on real devices; use Bootstrap utilities |
| Migration conflicts with existing LocalDB | Low | Medium | Drop/recreate DB during development |
| Time overrun on frontend polish | Medium | Medium | Prioritize function over form; use Bootstrap defaults |
| Concurrency test flakiness | Medium | High | Use Barrier synchronization; not Thread.Sleep |

---

## 7. Tools & Environment

- **.NET SDK**: 10.0.x
- **IDE**: Visual Studio 2022 or VS Code + C# Dev Kit
- **Database**: SQL Server LocalDB (comes with VS) or SSMS
- **Git**: Command line or GitHub Desktop
- **Testing**: `dotnet test` in terminal
- **EF Core CLI**: `dotnet ef` commands

---

## 8. Next Steps

1. **Begin Phase 2**: Create solution and projects
2. **Verify**: All projects build
3. **Commit**: `chore: initialize clean architecture solution`

---

*This plan is the execution roadmap. Each phase must pass its verification gate before proceeding.*