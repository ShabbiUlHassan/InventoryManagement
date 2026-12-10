# Inventory Management System

A .NET 9 ASP.NET Core MVC application for tracking products and stock levels through an immutable stock movement log (goods received / issued). Current stock is derived from movement history (`SUM(In) - SUM(Out)`) rather than stored, products are soft-deactivated instead of deleted, and concurrent stock updates are protected with optimistic concurrency (`ROWVERSION` + `StockRevision`).

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [SQL Server LocalDB](https://docs.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-localdb) (included with Visual Studio)
- Visual Studio 2022 17.8+ or VS Code with the C# Dev Kit (optional)
- EF Core CLI tools for migrations: `dotnet tool install --global dotnet-ef` (optional — the app migrates and seeds automatically on startup)

## Setup and Run

### 1. Clone and restore

```bash
git clone <https://github.com/ShabbiUlHassan/InventoryManagement>
cd InventoryManagement
dotnet restore
```

### 2. (Optional) Create the database

The app runs migrations and seeds sample data automatically on startup. To apply migrations manually instead:

```bash
dotnet ef database update \
  --project src/InventoryManagement.Infrastructure/InventoryManagement.Infrastructure.csproj \
  --startup-project src/InventoryManagement.Web/InventoryManagement.Web.csproj
```

This creates the `InventoryManagementDb` database in LocalDB using the `DefaultConnection` string in `src/InventoryManagement.Web/appsettings.json`.

### 3. Run the application

```bash
dotnet run --project src/InventoryManagement.Web/InventoryManagement.Web.csproj
```

Or press **F5** in Visual Studio.

- **URL:** https://localhost:54954 (see `src/InventoryManagement.Web/Properties/launchSettings.json`)
- **Dashboard:** landing page with stock summary and low-stock alerts
- **Products:** `/Products` — list, create, edit, view details, and record stock movements

## Running Tests

```bash
dotnet test                                   # all tests
dotnet test tests/InventoryManagement.UnitTests/
```
