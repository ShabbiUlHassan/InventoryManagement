# Inventory Management System

A .NET 9 ASP.NET Core MVC application for tracking products and stock levels through movement logs (goods received/issued). Built as a technical assessment for DevExcel IT Solutions.

## Features

### Core Functionality
- **Product Management**: Create, view, edit, and soft-deactivate products
- **Stock Movements**: Record Stock In (received) and Stock Out (issued) movements
- **Current Stock Calculation**: Derived from movement history (`SUM(In) - SUM(Out)`) — never stored directly
- **Product List**: Search by SKU/Name, pagination, sorting, low-stock visual indicators
- **Product Details**: Movement history, current stock, record new movements
- **Dashboard**: Total active SKUs, low-stock count, low-stock product list

### Business Rules
- SKU must be unique (case-insensitive)
- Movement quantity must be positive
- Stock Out cannot reduce current stock below zero
- Products are soft-deactivated (preserves history)
- Movements are immutable (audit trail)

### Concurrency Protection
- **Optimistic concurrency** using SQL Server `ROWVERSION` + application-managed `StockRevision`
- Explicit transactions protect the check-then-act pattern
- Friendly conflict messages with fresh stock values
- Tested with real concurrent scenarios

### Technical Highlights
- **Clean Architecture**: 4 projects (Domain, Application, Infrastructure, Web)
- **CQRS-lite**: Separate command/query handlers, read/write DTO separation
- **FluentValidation** for input validation
- **Result pattern** for error handling (no exceptions for expected failures)
- **Structured logging** with Serilog (correlation IDs)
- **Responsive UI** with Bootstrap 5 (desktop, tablet, mobile)
- **Accessibility**: Semantic HTML, ARIA labels, keyboard navigation

## Technology Stack

| Layer | Technology |
|-------|------------|
| Runtime | .NET 9 (LTS) |
| Framework | ASP.NET Core MVC |
| UI | Razor Views + Bootstrap 5 |
| Database | SQL Server LocalDB |
| ORM | Entity Framework Core 9 (Code First) |
| Validation | FluentValidation |
| Logging | Serilog |
| Testing | xUnit, FluentAssertions, Moq |

## Project Structure

```
InventoryManagement.sln
├── src/
│   ├── InventoryManagement.Domain          # Entities, enums, domain exceptions
│   ├── InventoryManagement.Application     # Use cases, DTOs, interfaces, validators
│   ├── InventoryManagement.Infrastructure  # EF Core, repositories, migrations, seed
│   └── InventoryManagement.Web             # MVC controllers, ViewModels, Razor Views
├── tests/
│   ├── InventoryManagement.UnitTests       # Domain & application unit tests
│   └── InventoryManagement.IntegrationTests # Database & concurrency integration tests
└── docs/                                   # Design documentation
```

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [SQL Server LocalDB](https://docs.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-localdb) (installed with Visual Studio)
- Visual Studio 2022 17.8+ or VS Code with C# Dev Kit

## Getting Started

### 1. Clone and Open
```bash
git clone <repository-url>
cd InventoryManagement
# Open InventoryManagement.sln in Visual Studio
```

### 2. Restore Packages
```bash
dotnet restore
```
Or use Visual Studio: Right-click solution → Restore NuGet Packages

### 3. Run Database Migrations
```bash
# From the solution root
cd src/InventoryManagement.Infrastructure
dotnet ef database update \
  --project InventoryManagement.Infrastructure.csproj \
  --startup-project ../InventoryManagement.Web/InventoryManagement.Web.csproj
```

This creates `InventoryManagementDb` in LocalDB with schema and seed data.

### 4. Run the Application
```bash
# From solution root
dotnet run --project src/InventoryManagement.Web/InventoryManagement.Web.csproj
```

Or press **F5** in Visual Studio.

### 5. Access the Application
- **URL**: https://localhost:7xxx (shown in console)
- **Dashboard**: Landing page with metrics
- **Products**: `/Products` - list, create, edit, details

## Seed Data

The application seeds 8 products with realistic movement histories:

| Product | SKU | Reorder | Current Stock | Status |
|---------|-----|---------|---------------|--------|
| Dell XPS 15 Laptop | LAPTOP-001 | 5 | 8 | ✅ OK |
| Logitech MX Master 3S | MOUSE-001 | 10 | 15 | ✅ OK |
| Keychron K2 v2 | KEYBOARD-001 | 8 | 12 | ✅ OK |
| LG 27" 4K Monitor | MONITOR-001 | 3 | 2 | 🔴 Low |
| Sony WH-1000XM5 | HEADSET-001 | 5 | 7 | ✅ OK |
| CalDigit TS4 Dock | DOCK-001 | 2 | 1 | 🔴 Low |
| Logitech Brio 4K | WEBCAM-001 | 5 | 5 | 🟡 At Reorder |
| Samsung 990 Pro 2TB | SSD-001 | 10 | 20 | ✅ OK |

**Dashboard shows**: 8 active SKUs, 3 at/below reorder level

## Running Tests

```bash
# All tests
dotnet test

# Unit tests only
dotnet test tests/InventoryManagement.UnitTests/

# Integration tests only (requires LocalDB)
dotnet test tests/InventoryManagement.IntegrationTests/
```

### Test Coverage
- **Domain**: Entity invariants, SKU normalization, stock calculations
- **Validators**: All FluentValidation rules
- **Concurrency**: 4 integration test scenarios with real SQL Server

## Concurrency Design

The critical requirement: *Two simultaneous Stock Out requests must not both succeed if combined quantity exceeds available stock.*

### Approach
1. **RowVersion** (SQL Server `timestamp`) on `Product` and `StockMovement`
2. **StockRevision** (int) on `Product` — incremented on every movement
3. **Explicit transaction** covering:
   - Load Product (with RowVersion)
   - Calculate current stock (fresh read)
   - Validate quantity
   - Insert StockMovement
   - Increment StockRevision
   - SaveChanges (EF Core checks RowVersion)
4. **Conflict handling**: Rollback → recalculate stock → friendly message

### Tested Scenarios
- Two simultaneous Stock Out → only one succeeds
- Simultaneous Stock In + Stock Out → both eventually succeed on retry
- Two simultaneous Stock In → both eventually succeed on retry
- Failed validation → no orphaned movement records

## Architecture Decisions

### Why Clean Architecture?
- Separation of concerns (domain logic isolated from infrastructure)
- Testability (handlers can be unit tested with mocks)
- Maintainability (clear boundaries, dependency inversion)

### Why Derived Stock?
- Prevents "someone typed the wrong number" bugs
- Audit trail: every stock change is a recorded movement
- Compensating movements for corrections

### Why Soft Delete?
- Preserves movement history for audit/compliance
- Products can be reactivated
- Referential integrity with StockMovements

### Why RowVersion + StockRevision?
- RowVersion alone doesn't change when only StockMovements are inserted
- StockRevision forces a Product row update, triggering new RowVersion
- Works across scaled instances (database-native)

## Configuration

### Connection String (appsettings.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=InventoryManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
```

### Logging (Serilog)
Structured logs written to:
- Console (development)
- `logs/inventory-.log` (rolling daily)

## Assumptions & Limitations

### Assumptions
- Single-tenant, no authentication/authorization
- SKU uniqueness is case-insensitive
- No multi-warehouse support
- Reorder level defaults to 0

### Known Limitations
- No CSV export (stretch goal not selected)
- No REST API endpoint (stretch goal not selected)
- No user management
- Movement notes limited to 500 chars

### Future Improvements
- Add authentication/authorization (roles: admin, warehouse clerk)
- Multi-warehouse support with location tracking
- Purchase/Sales order integration
- Reporting & analytics dashboard
- Automated low-stock notifications
- API for external integrations

## License

This project was created as a technical assessment for DevExcel IT Solutions.

---

## Interview Preparation

See [`docs/08-interview-preparation.md`](docs/08-interview-preparation.md) for detailed explanations of:
- Clean Architecture & dependency inversion
- CQRS pattern & DTO separation
- Repository & Unit of Work patterns
- EF Core configuration & LINQ aggregation
- Optimistic concurrency with RowVersion
- Race condition handling
- Async/await best practices
- Testing strategy