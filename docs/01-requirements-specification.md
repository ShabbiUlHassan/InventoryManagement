# 01 - Requirements Specification

## Inventory & Stock Movements Module

**Document Version:** 1.0  
**Date:** 2026-12-09  
**Source:** DevExcel IT Solutions Technical Assessment (PDF, 4 pages)  
**Project:** InventoryManagement  

---

## 1. Project Overview

### 1.1 Purpose
Build a small, self-contained end-to-end module for tracking products and their stock levels. The critical design principle: **stock level is never edited directly** — it is derived from a log of stock movements (goods received in, goods issued out). This is how real inventory systems avoid "someone typed the wrong number" bugs.

### 1.2 Scope
- **Core:** Three working screens (Product List, Product Detail, Create/Edit Product) with full CRUD and movement recording
- **Stretch Goals (all four selected):** Pagination/sorting, optimistic concurrency, basic audit/structured logging, tiny dashboard
- **Tech Stack (mandatory):** .NET 10, ASP.NET Core MVC, Razor Views, Bootstrap 5, SQL Server LocalDB, Entity Framework Core
- **Architecture:** Four-project Clean Architecture

### 1.3 Target Audience
Internal warehouse/stock management users who need to track product inventory through movement logs.

### 1.4 Out of Scope
- Separate SPA frontend (React, Angular, etc.)
- Blazor frontend (allowed but earns no bonus)
- Full authentication/authorization system
- Multi-warehouse support
- Purchase order / sales order workflows
- Reporting beyond the tiny dashboard

---

## 2. Mandatory Functional Requirements

| ID | Requirement | Source | Priority |
|---|---|---|---|
| **FR-001** | **Product List Screen** — Display a table with columns: SKU, Name, Current Stock, Reorder Level | PDF §4 | Mandatory |
| **FR-002** | **Text Search** — Filter product list by SKU and/or Name (server-side) | PDF §4 | Mandatory |
| **FR-003** | **Low Stock Visual Flag** — Visually highlight products at or below reorder level (e.g., "Low stock" badge) | PDF §4 | Mandatory |
| **FR-004** | **Product Detail Screen** — Show product info, current stock, and chronological movement history | PDF §4 | Mandatory |
| **FR-005** | **Record Movement Form** — On product detail, form to record a movement (In/Out, Quantity, Note) | PDF §4 | Mandatory |
| **FR-006** | **Create Product Screen** — Add a new product with all fields | PDF §4 | Mandatory |
| **FR-007** | **Edit Product Screen** — Edit existing product fields | PDF §4 | Mandatory |
| **FR-008** | **Server-side Validation** — All forms must have server-side validation; client-side is optional enhancement | PDF §4 | Mandatory |
| **FR-009** | **Soft Deactivate** — Removing a product sets `IsActive = false` (not hard delete) | PDF §4 | Mandatory |
| **FR-010** | **Current Stock Calculation** — Computed as `SUM(In) - SUM(Out)` per product; never stored as editable field | PDF §4 | Mandatory |
| **FR-011** | **Stock Cannot Go Below Zero** — "Out" movement rejected if it would reduce current stock < 0; clear message shows available stock | PDF §4 | Mandatory |

---

## 3. Selected Stretch Goals

| ID | Stretch Goal | Source | Decision |
|---|---|---|---|
| **SG-001** | **Pagination and/or sorting on the product list** | PDF §5 | **Selected** — Implement both pagination and sorting |
| **SG-002** | **Optimistic-concurrency handling (row version) with a clean conflict message** | PDF §5 | **Selected** — Use SQL Server `RowVersion` / `timestamp` |
| **SG-003** | **Basic audit fields / structured logging** | PDF §5 | **Selected** — `CreatedUtc`, `UpdatedUtc`, `CreatedBy` on entities; Serilog structured logging |
| **SG-004** | **A tiny dashboard: total SKUs, count below reorder level** | PDF §5 | **Selected** — Add dashboard as landing page or accessible from nav |

| ID | Stretch Goal | Source | Decision |
|---|---|---|---|
| **SG-005** | CSV export of a product's movement history | PDF §5 | Not Selected |
| **SG-006** | A simple API endpoint returning stock as JSON | PDF §5 | Not Selected |

---

## 4. Business Rules

| ID | Rule | Description | Enforcement |
|---|---|---|---|
| **BR-001** | **SKU Uniqueness** | SKU must be unique across all products (case-insensitive recommended) | Database unique index + server-side validation with friendly error message |
| **BR-002** | **Positive Quantity** | Movement quantity must be a positive integer (> 0) | Server-side validation; reject zero/negative |
| **BR-003** | **Stock Non-Negative** | An "Out" movement must never reduce current stock below zero | **Critical** — Check current stock (sum of movements) before allowing Out; reject with message showing available quantity |
| **BR-004** | **Soft Delete** | Products are deactivated (`IsActive = false`), not hard deleted | Application logic; explain reasoning in README |
| **BR-005** | **Movement Immutability** | Once recorded, a stock movement should not be editable/deletable (audit trail) | Application logic; no edit/delete UI for movements |
| **BR-006** | **Current Stock Derivation** | Current stock is ALWAYS computed from movements; never stored directly | Domain logic; if cached, must stay consistent |

---

## 5. Database Requirements

| ID | Requirement | Detail |
|---|---|---|
| **DB-001** | **Database Engine** | SQL Server LocalDB (as agreed) |
| **DB-002** | **ORM** | Entity Framework Core with Code-First Migrations |
| **DB-003** | **Product Table** | `Id` (PK), `Sku` (unique, indexed), `Name`, `Description` (nullable), `ReorderLevel` (int, default 0), `IsActive` (bool, default true), `CreatedUtc`, `UpdatedUtc`, `RowVersion` (concurrency token) |
| **DB-004** | **StockMovement Table** | `Id` (PK), `ProductId` (FK), `Type` (enum: In/Out), `Quantity` (int > 0), `Note` (nullable), `CreatedUtc`, `RowVersion` |
| **DB-005** | **Indexes** | Unique index on `Product.Sku`; FK index on `StockMovement.ProductId`; consider index on `StockMovement.CreatedUtc` for history queries |
| **DB-006** | **Seed Data** | Include seed script or migration data for demo/testing |
| **DB-007** | **Concurrency Token** | `RowVersion` (byte[]) on both entities for optimistic concurrency (SG-002) |
| **DB-008** | **Audit Fields** | `CreatedUtc`, `UpdatedUtc` on all entities (SG-003) |

---

## 6. UI Requirements

| ID | Requirement | Detail |
|---|---|---|
| **UI-001** | **Framework** | ASP.NET Core MVC with Razor Views |
| **UI-002** | **CSS Library** | Bootstrap 5 (as agreed) |
| **UI-003** | **Navigation** | Consistent layout with nav bar linking: Dashboard, Product List, Create Product |
| **UI-004** | **Product List** | Table with SKU, Name, Current Stock, Reorder Level; search box; pagination; sortable columns; low-stock badge (red/yellow) |
| **UI-005** | **Product Detail** | Product header (SKU, Name, Description, Reorder Level, IsActive), Current Stock prominent, Movement History table (Date, Type, Quantity, Note), Record Movement form |
| **UI-006** | **Create/Edit Product** | Form with validation summary and field-level errors; SKU, Name, Description, Reorder Level, IsActive |
| **UI-007** | **Validation Display** | Server-side validation errors shown in validation summary and/or next to fields; never yellow screen of death |
| **UI-008** | **Concurrency Conflict Message** | Clean, user-friendly message when optimistic concurrency conflict occurs (e.g., "This record was modified by another user. Please refresh and try again.") |
| **UI-009** | **Dashboard** | Cards showing: Total SKUs (active), Count Below Reorder Level, optionally recent movements |
| **UI-010** | **Responsive** | Usable on desktop and tablet (Bootstrap 5 grid) |
| **UI-011** | **Accessibility** | Semantic HTML, labels for inputs, sufficient contrast, keyboard navigable |

---

## 7. Non-Functional Requirements

| ID | Requirement | Detail |
|---|---|---|
| **NFR-001** | **Architecture** | Four-project Clean Architecture: Domain, Application, Infrastructure, Web (MVC) |
| **NFR-002** | **Separation of Concerns** | No business logic in views; no 200-line controller actions; thin controllers calling application services |
| **NFR-003** | **Code Quality** | Meaningful names, small methods, no dead/commented-out code in final commit |
| **NFR-004** | **Error Handling** | Graceful handling of: not found, invalid input, concurrency conflicts, DB errors — no unhandled exceptions reaching user |
| **NFR-005** | **Logging** | Structured logging (Serilog) with correlation IDs; log key operations (movement recorded, product created, validation failures) |
| **NFR-006** | **Performance** | Product list queries should be efficient (pagination, indexed search); current stock computed via optimized query (not N+1) |
| **NFR-007** | **Maintainability** | Clear project structure, dependency inversion, interfaces in Application consumed by Infrastructure |
| **NFR-008** | **Runtime** | .NET 10 (LTS), C# latest language version |

---

## 8. Validation and Error Scenarios

| ID | Scenario | Expected Behavior |
|---|---|---|
| **VAL-001** | Duplicate SKU on create | Friendly error: "SKU 'ABC123' already exists. Please choose a different SKU." |
| **VAL-002** | Duplicate SKU on edit | Same as VAL-001 |
| **VAL-003** | Movement quantity ≤ 0 | Error: "Quantity must be a positive integer." |
| **VAL-004** | Out movement exceeds available stock | Error: "Insufficient stock. Only {available} units available. Requested: {requested}." |
| **VAL-005** | Product not found (detail/edit) | 404 page or friendly "Product not found" message |
| **VAL-006** | Concurrency conflict on product edit | Friendly message: "This product was modified by another user. Please reload and try again." |
| **VAL-007** | Concurrency conflict on movement | Friendly message (similar) |
| **VAL-008** | Required fields empty | Field-level validation: "SKU is required", "Name is required" |
| **VAL-009** | Database unavailable | Generic error page with correlation ID; logged for diagnostics |
| **VAL-010** | Soft-deactivated product | Still viewable in detail; not shown in active product list by default; cannot record new movements |

---

## 9. Concurrency Requirements

| ID | Requirement | Detail |
|---|---|---|
| **CON-001** | **Optimistic Concurrency on Product** | `RowVersion` column; EF Core concurrency token; handle `DbUpdateConcurrencyException` |
| **CON-002** | **Optimistic Concurrency on StockMovement** | `RowVersion` column; same handling |
| **CON-003** | **Race Condition: Stock Below Zero** | **Critical** — The "key rule" from PDF: two simultaneous "Out" requests must not both succeed if combined quantity > available stock. Implementation options: (a) Database-level check constraint with serializable transaction, (b) Application-level lock per product, (c) Optimistic concurrency on a "current stock" cached column with retry logic. **Selected approach: Application-level lock (per-product semaphore) + re-check inside transaction** — ensures correctness without heavy isolation levels. |
| **CON-004** | **Concurrency Conflict UX** | Clean message, no stack trace; user can refresh and retry |

---

## 10. Testing Requirements

| ID | Requirement | Detail |
|---|---|---|
| **TEST-001** | **Unit Test: Stock Calculation** | Verify `CurrentStock = Sum(In) - Sum(Out)` for various movement combinations |
| **TEST-002** | **Unit Test: Out Movement Rejected When Insufficient Stock** | Attempt Out > available → rejected with correct message |
| **TEST-003** | **Unit Test: Out Movement At Exact Stock Level** | Out == available → succeeds, stock becomes 0 |
| **TEST-004** | **Unit Test: Concurrency Conflict Detection** | Simulate concurrent edits → `DbUpdateConcurrencyException` caught and handled |
| **TEST-005** | **Unit Test: Race Condition (Stock Below Zero)** | Simulate two simultaneous Out requests → only one succeeds |
| **TEST-006** | **Integration Test: Product CRUD** | Create, read, update, deactivate product via application service |
| **TEST-007** | **Integration Test: Movement Recording** | Record In/Out movements; verify stock updates correctly |
| **TEST-008** | **Test Coverage Note** | Full coverage not expected; focus on "testing the right things" (core rules) |

---

## 11. Deliverables

| ID | Deliverable | Requirement |
|---|---|---|
| **DEL-001** | **Git Repository** | GitHub/GitLab link or zip with `.git` folder; readable incremental commit history (meaningful commits, not one giant commit) |
| **DEL-002** | **README.md** | How to run (commands, DB setup, seed data), assumptions made, what you'd improve with more time |
| **DEL-003** | **AI_NOTES.md** | (or section in README) Which AI tools used, what for (scaffolding, LINQ, styling, tests), one example of AI error caught and corrected |
| **DEL-004** | **Working Application** | Runs with minimal setup; EF Core migrations included; seed data works |
| **DEL-005** | **Documentation** | This requirements spec + any architecture decision records |

---

## 12. Assumptions and Open Questions

### 12.1 Confirmed Decisions (Not in PDF, Agreed Upon)
- ✅ .NET 10 (LTS)
- ✅ Four-project Clean Architecture (Domain, Application, Infrastructure, Web)
- ✅ ASP.NET Core MVC (not Razor Pages)
- ✅ Razor Views + Bootstrap 5
- ✅ SQL Server LocalDB
- ✅ Entity Framework Core with Migrations
- ✅ No Blazor, No React/Angular, No separate SPA
- ✅ Optimistic concurrency using SQL Server `RowVersion` (`byte[]`)
- ✅ All four stretch goals implemented (SG-001 through SG-004)

### 12.2 Assumptions
| ID | Assumption | Rationale |
|---|---|---|
| **A-001** | SKU uniqueness is case-insensitive | Typical for inventory systems; "ABC123" == "abc123" |
| **A-002** | Movement Type is an enum (In/Out) not string | Type safety; avoids typos |
| **A-003** | ReorderLevel defaults to 0 | PDF says "default 0" |
| **A-004** | IsActive defaults to true | Standard soft-delete pattern |
| **A-005** | CreatedUtc set on creation; UpdatedUtc updated on each change | Audit trail (SG-003) |
| **A-006** | No authentication/authorization in scope | PDF doesn't mention it; "small module" |
| **A-007** | Dashboard is the landing page (root URL) | SG-004 makes sense as entry point |
| **A-008** | Movement history shows all movements (In and Out) chronologically | PDF says "chronological movement history" |
| **A-009** | Search is case-insensitive | Better UX |
| **A-010** | Pagination page size: 10 or 20 items | Standard; configurable |

### 12.3 Open Questions (Require Your Decision)
| ID | Question | Options | Recommendation |
|---|---|---|---|
| **OQ-001** | **Race condition implementation** for stock-below-zero? | (a) Per-product `SemaphoreSlim` in memory (single instance) / (b) `sp_getapplock` in SQL Server / (c) Optimistic retry with cached `CurrentStock` column / (d) Serializable transaction isolation | **(b) `sp_getapplock`** — works across scaled instances, database-native, clean |
| **OQ-002** | **Concurrency token on StockMovement** — needed? | Yes / No | **Yes** — for completeness (SG-002 says "optimistic-concurrency handling") |
| **OQ-003** | **Dashboard metrics**: include inactive products in "Total SKUs"? | Active only / All | **Active only** (IsActive = true) — more useful |
| **OQ-004** | **CSV Export** (SG-005) — add later as bonus? | Yes / No | **No** — not in selected stretch goals |
| **OQ-005** | **API Endpoint** (SG-006) — add later? | Yes / No | **No** — not in selected stretch goals |
| **OQ-006** | **CreatedBy / UpdatedBy** — who sets these? | Hardcoded "system" / Claim from future auth / Omit | **Omit for now** — no auth; CreatedUtc/UpdatedUtc sufficient |
| **OQ-007** | **Delete Movement** — ever allowed? | Never (audit) / Admin only | **Never** — BR-005 |

---

## 13. Acceptance Criteria

| ID | Criterion | Verification |
|---|---|---|
| **AC-001** | Application builds and runs on .NET 10 | `dotnet build` succeeds; `dotnet run` starts app |
| **AC-002** | Database creates via EF migrations | `dotnet ef database update` creates schema with seed data |
| **AC-003** | Product List displays with search, pagination, sorting, low-stock badge | Manual test: navigate to list; search works; page/sort works; badge shows |
| **AC-004** | Create Product validates SKU uniqueness | Try duplicate SKU → friendly error |
| **AC-005** | Edit Product works with concurrency handling | Open two tabs; edit in one; save in other → conflict message |
| **AC-006** | Product Detail shows current stock computed from movements | Add movements; verify stock = In - Out |
| **AC-007** | Record Out movement rejects when stock would go negative | Stock=5; try Out 6 → error shows "Only 5 available" |
| **AC-008** | Record Out movement at exact stock succeeds | Stock=5; Out 5 → succeeds, stock=0 |
| **AC-009** | Two simultaneous Out requests: only one succeeds (race condition) | Integration test or manual concurrent requests |
| **AC-010** | Soft deactivate hides from active list, preserves history | Deactivate → not in list (default); detail still accessible |
| **AC-011** | Dashboard shows total SKUs and count below reorder | Navigate to dashboard; numbers match database |
| **AC-012** | Structured logging outputs correlation IDs | Check log output for JSON structure with correlation ID |
| **AC-013** | Unit tests pass for stock calculation and zero-stock rule | `dotnet test` → relevant tests pass |
| **AC-014** | README.md explains run steps, assumptions, future improvements | README exists and is complete |
| **AC-015** | AI_NOTES.md documents AI usage and one corrected error | AI_NOTES exists and is honest |
| **AC-016** | Git history shows incremental, meaningful commits | `git log --oneline` shows multiple descriptive commits |
| **AC-017** | No yellow screen of death for any validation/error scenario | Test all VAL-001 through VAL-010 |

---

## Summary of Key Requirements & Ambiguities

### Most Important Requirements (Priority Order)
1. **CON-003 / BR-003** — Stock never goes below zero, even under concurrency (the "single most informative part")
2. **FR-010** — Stock derived from movements, never stored directly
3. **FR-001–FR-011** — Three core screens working together
4. **SG-002** — Optimistic concurrency with RowVersion
5. **NFR-001/NFR-002** — Clean Architecture, separation of concerns
6. **TEST-001–TEST-005** — Unit tests on the critical rules

### Ambiguities Requiring Your Decision
| # | Question | Needs Decision? |
|---|---|---|
| **OQ-001** | Race condition implementation strategy (`sp_getapplock` vs in-memory lock vs optimistic retry) | **YES** — Critical for correctness |
| **OQ-003** | Dashboard: count active only or all products? | **YES** — Affects metric |
| **OQ-006** | CreatedBy/UpdatedBy fields — include or omit? | **YES** — Affects domain model |
| **OQ-007** | Confirm: movements are never deletable/editable | **YES** — Confirms BR-005 |

---

*Generated from DevExcel IT Solutions Technical Assessment PDF (4 pages) plus confirmed architectural decisions.*