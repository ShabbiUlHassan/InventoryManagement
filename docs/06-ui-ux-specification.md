# 06 - UI/UX Specification

## Inventory Management System

**Document Version:** 1.0  
**Date:** 2026-12-09  
**Status:** Phase 1 - UI/UX Design  

---

## 1. Design Principles

| Principle | Application |
|-----------|-------------|
| **Clean & Professional** | Neutral colors, consistent spacing, purposeful typography |
| **Modern SaaS Feel** | Sidebar navigation, card-based layouts, subtle shadows |
| **Responsive First** | Mobile-friendly at all breakpoints |
| **Accessible** | Semantic HTML, ARIA labels, keyboard navigation, WCAG AA contrast |
| **No Decoration** | Every visual element serves a purpose |

---

## 2. Color Palette

```css
:root {
  /* Primary - Professional blue */
  --primary: #2563eb;
  --primary-hover: #1d4ed8;
  --primary-light: #dbeafe;
  --primary-dark: #1e3a8a;
  
  /* Semantic Colors */
  --success: #059669;
  --success-light: #d1fae5;
  --warning: #d97706;
  --warning-light: #fef3c7;
  --danger: #dc2626;
  --danger-light: #fee2e2;
  --info: #0891b2;
  --info-light: #cffafe;
  
  /* Neutral */
  --gray-50: #f9fafb;
  --gray-100: #f3f4f6;
  --gray-200: #e5e7eb;
  --gray-300: #d1d5db;
  --gray-400: #9ca3af;
  --gray-500: #6b7280;
  --gray-600: #4b5563;
  --gray-700: #374151;
  --gray-800: #1f2937;
  --gray-900: #111827;
  
  /* Background */
  --bg-primary: #ffffff;
  --bg-secondary: #f9fafb;
  --bg-tertiary: #f3f4f6;
  --bg-sidebar: #1f2937;
  
  /* Text */
  --text-primary: #111827;
  --text-secondary: #4b5563;
  --text-muted: #9ca3af;
  --text-on-dark: #f9fafb;
  
  /* Borders */
  --border-light: #e5e7eb;
  --border-medium: #d1d5db;
  
  /* Shadows */
  --shadow-sm: 0 1px 2px 0 rgb(0 0 0 / 0.05);
  --shadow: 0 1px 3px 0 rgb(0 0 0 / 0.1), 0 1px 2px -1px rgb(0 0 0 / 0.1);
  --shadow-md: 0 4px 6px -1px rgb(0 0 0 / 0.1), 0 2px 4px -2px rgb(0 0 0 / 0.1);
  --shadow-lg: 0 10px 15px -3px rgb(0 0 0 / 0.1), 0 4px 6px -4px rgb(0 0 0 / 0.1);
  
  /* Border Radius */
  --radius-sm: 0.25rem;
  --radius: 0.375rem;
  --radius-md: 0.5rem;
  --radius-lg: 0.75rem;
  --radius-xl: 1rem;
  
  /* Spacing */
  --space-1: 0.25rem;
  --space-2: 0.5rem;
  --space-3: 0.75rem;
  --space-4: 1rem;
  --space-5: 1.25rem;
  --space-6: 1.5rem;
  --space-8: 2rem;
  
  /* Transitions */
  --transition-fast: 150ms ease;
  --transition: 200ms ease;
}
```

---

## 3. Typography

```css
:root {
  --font-sans: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  --font-mono: 'JetBrains Mono', 'Fira Code', Consolas, monospace;
  
  --text-xs: 0.75rem;    /* 12px */
  --text-sm: 0.875rem;   /* 14px */
  --text-base: 1rem;     /* 16px */
  --text-lg: 1.125rem;   /* 18px */
  --text-xl: 1.25rem;    /* 20px */
  --text-2xl: 1.5rem;    /* 24px */
  --text-3xl: 1.875rem;  /* 30px */
}

body {
  font-family: var(--font-sans);
  font-size: var(--text-base);
  line-height: 1.6;
  color: var(--text-primary);
  background-color: var(--bg-secondary);
}

h1 { font-size: var(--text-3xl); font-weight: 700; line-height: 1.2; }
h2 { font-size: var(--text-2xl); font-weight: 600; line-height: 1.3; }
h3 { font-size: var(--text-xl); font-weight: 600; line-height: 1.4; }
h4 { font-size: var(--text-lg); font-weight: 600; line-height: 1.4; }
```

---

## 4. Layout Architecture

### 4.1 Desktop (≥1024px)

```
┌─────────────────────────────────────────────────────────────────────┐
│  Header (60px)  │                                                   │
│  ───────────────┤                                                   │
│  Sidebar (260px)│              Main Content Area                    │
│                 │                                                   │
│  ┌────────────┐ │  ┌────────────────────────────────────────────┐  │
│  │  Logo      │ │  │  Page Header (Title + Actions)             │  │
│  ├────────────┤ │  ├────────────────────────────────────────────┤  │
│  │  Nav Items │ │  │                                            │  │
│  │            │ │  │          Content (Cards/Tables/Forms)      │  │
│  │  Dashboard │ │  │                                            │  │
│  │  Products  │ │  │                                            │  │
│  ├────────────┤ │  │                                            │  │
│  │  User/Menu │ │  │                                            │  │
│  └────────────┘ │  └────────────────────────────────────────────┘  │
└─────────────────┴───────────────────────────────────────────────────┘
```

### 4.2 Tablet (768px-1023px)

- Collapsible sidebar (overlay)
- Header with hamburger menu
- Stacked cards on dashboard
- Horizontal scroll on tables if needed

### 4.3 Mobile (<768px)

- Full-width layout
- Sidebar as slide-over drawer
- Stacked form fields
- Card-based product list (instead of table)
- Simplified actions (dropdown menus)

---

## 5. Navigation Structure

```
┌─ Inventory Management ──────────────────────────────────────────┐
│                                                                   │
│  ☰  Inventory Management          [User] [Notifications] [Theme] │
│                                                                   │
│  ┌─ MAIN ─────────────────────────────────────────────────────┐  │
│  │  📊  Dashboard                                              │  │
│  │  📦  Products                                               │  │
│  │       ├─ All Products                                       │  │
│  │       ├─ Low Stock                                          │  │
│  │       └─ + New Product                                      │  │
│  └─────────────────────────────────────────────────────────────┘  │
│                                                                   │
│  ┌─ SETTINGS ──────────────────────────────────────────────────┐  │
│  │  ⚙️  Settings (future)                                        │  │
│  └──────────────────────────────────────────────────────────────┘  │
│                                                                   │
└───────────────────────────────────────────────────────────────────┘
```

---

## 6. Screen Specifications

### 6.1 Screen 1: Dashboard (Landing Page)

**Route:** `/` or `/Dashboard`

**ViewModel:** `DashboardViewModel`
```csharp
public sealed record DashboardViewModel(
    DashboardSummaryDto Summary,
    IReadOnlyList<LowStockProductDto> RecentLowStock
);
```

**Layout:**
```
┌─────────────────────────────────────────────────────────────────┐
│  Page Header                                                      │
│  ┌─────────────────────────┐  ┌─────────────────────────────┐   │
│  │  Dashboard              │  │  [+ New Product] (btn)       │   │
│  └─────────────────────────┘  └─────────────────────────────┘   │
├─────────────────────────────────────────────────────────────────┤
│  Metric Cards Row (4 columns desktop, 2 tablet, 1 mobile)      │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────┐ ┌────────────┐ │
│  │ Total SKUs  │ │ Low Stock   │ │ Total In    │ │ Total Out  │ │
│  │     8       │ │     3       │ │    96       │ │    26      │ │
│  │             │ │  ⚠️ Attention│ │             │ │            │ │
│  └─────────────┘ └─────────────┘ └─────────────┘ └────────────┘ │
├─────────────────────────────────────────────────────────────────┤
│  Low Stock Products Section                                     │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │ Products At/Below Reorder Level          [View All →]      │ │
│  ├────────────────────────────────────────────────────────────┤ │
│  │ SKU        │ Name              │ Stock │ Reorder │ Status  │ │
│  │ MONITOR-001│ LG 27" 4K Monitor │   2   │    3    │ 🔴 Low  │ │
│  │ DOCK-001   │ CalDigit TS4 Dock │   1   │    2    │ 🔴 Low  │ │
│  │ WEBCAM-001 │ Logitech Brio 4K  │   5   │    5    │ 🟡 At   │ │
│  └────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

**Mobile Card View:**
```
┌─────────────────────────────────┐
│ 📦 MONITOR-001                  │
│ LG 27" 4K Monitor               │
│ Stock: 2  |  Reorder: 3  🔴 Low │
├─────────────────────────────────┤
│ 📦 DOCK-001                     │
│ CalDigit TS4 Dock               │
│ Stock: 1  |  Reorder: 2  🔴 Low │
└─────────────────────────────────┘
```

---

### 6.2 Screen 2: Product List

**Route:** `/Products`

**ViewModel:** `ProductListViewModel`
```csharp
public sealed record ProductListViewModel(
    PagedResult<ProductListItemDto> Products,
    ProductListQuery Query
);
```

**Layout (Desktop):**
```
┌─────────────────────────────────────────────────────────────────┐
│  Page Header                                                      │
│  ┌─────────────────────────┐  ┌─────────────────────────────┐   │
│  │  Products               │  │  [+ New Product] (Primary)  │   │
│  └─────────────────────────┘  └─────────────────────────────┘   │
├─────────────────────────────────────────────────────────────────┤
│  Search & Filter Bar                                              │
│  ┌────────────────────────────────────────────────────────────┐  │
│  │ [Search SKU/Name...        ] [🔍]  [Active ▼] [Sort ▼]     │  │
│  └────────────────────────────────────────────────────────────┘  │
├─────────────────────────────────────────────────────────────────┤
│  Products Table                                                   │
│  ┌────┬───────────┬────────────┬────────┬──────────┬─────┬──────┐ │
│  │    │ SKU       │ Name       │ Stock  │ Reorder  │Status│Act. │ │
│  ├────┼───────────┼────────────┼────────┼──────────┼─────┼──────┤ │
│  │    │ LAPTOP-001│ Dell XPS 15│   8    │    5     │  ✅   │ 👁 ✏️│ │
│  │    │ MONITOR-001│ LG 27" 4K │   2    │    3     │  🔴  │ 👁 ✏️│ │
│  │    │ ...       │ ...        │  ...   │   ...    │  ... │ ... │ │
│  └────┴───────────┴────────────┴────────┴──────────┴─────┴──────┘ │
├─────────────────────────────────────────────────────────────────┤
│  Pagination                                                       │
│  ← Prev  1  2  3  Next →     Showing 1-10 of 24    [20 per page] │
└─────────────────────────────────────────────────────────────────┘
```

**Status Badges:**
- 🟢 **OK** (Green): Stock > ReorderLevel
- 🟡 **At Reorder** (Yellow): Stock == ReorderLevel
- 🔴 **Low Stock** (Red): Stock < ReorderLevel
- ⚪ **Inactive** (Gray): IsActive == false

**Sortable Columns:** SKU, Name, Current Stock, Reorder Level

**Mobile Card View:**
```
┌────────────────────────────────────────┐
│ LAPTOP-001          🟢 8 in stock      │
│ Dell XPS 15                                │
│ Reorder: 5                    [View] [Edit]│
├────────────────────────────────────────┤
│ MONITOR-001         🔴 2 in stock      │
│ LG 27" 4K Monitor                          │
│ Reorder: 3                    [View] [Edit]│
└────────────────────────────────────────┘
```

---

### 6.3 Screen 3: Product Details

**Route:** `/Products/Details/{id}`

**ViewModel:** `ProductDetailsViewModel`
```csharp
public sealed record ProductDetailsViewModel(
    ProductDetailsDto Product,
    RecordMovementViewModel MovementForm
);
```

**Layout:**
```
┌─────────────────────────────────────────────────────────────────┐
│  Page Header                                                      │
│  ┌───────────────────────────────────────────────────────────┐  │
│  │  LAPTOP-001  •  Dell XPS 15                    [Edit] [⋮] │  │
│  └───────────────────────────────────────────────────────────┘  │
├─────────────────────────────────────────────────────────────────┤
│  Product Info Card                      │  Current Stock Card   │
│  ┌──────────────────────────────────┐  │  ┌──────────────────┐  │
│  │ SKU:         LAPTOP-001          │  │  │       8          │  │
│  │ Name:        Dell XPS 15         │  │  │   Units in Stock │  │
│  │ Description: 15.6" 4K OLED...    │  │  │                  │  │
│  │ Reorder:     5 units             │  │  │ Reorder: 5       │  │
│  │ Status:      ✅ Active           │  │  │ [🟢 OK]          │  │
│  │ Created:     2026-01-15          │  │  └──────────────────┘  │
│  └──────────────────────────────────┘  └─────────────────────────┘
├─────────────────────────────────────────────────────────────────┤
│  Record Movement                              │  Movement History│
│  ┌───────────────────────────────────────┐   │  ┌────────────┐  │
│  │ Type:  [In  ▼]  [Out ▼]               │   │  │ Date  │Type││
│  │ Qty:   [________]  (required, >0)     │   │  ├──────┼────┤│
│  │ Note:  [________________________]     │   │  │ 1/15 │ In ││
│  │                          [Record]     │   │  │ 1/10 │ Out││
│  └───────────────────────────────────────┘   │  │ ...  │ ...││
│                                               │  └────────────┘  │
└─────────────────────────────────────────────────────────────────┘
```

**Movement History Table (Desktop):**
| Date | Type | Quantity | Note |
|------|------|----------|------|
| 2026-01-15 14:30 | 🟢 In | +10 | Initial stock |
| 2026-01-16 09:15 | 🔴 Out | -2 | Sold to customer |

**Movement Types:**
- **In** (Green badge, + prefix)
- **Out** (Red badge, - prefix)

**Mobile:** Stacked cards for movement history

---

### 6.4 Screen 4: Create Product

**Route:** `/Products/Create`

**ViewModel:** `CreateProductViewModel`
```csharp
public sealed record CreateProductViewModel(
    string Sku,
    string Name,
    string? Description,
    int ReorderLevel
);
```

**Layout:**
```
┌─────────────────────────────────────────────────────────────────┐
│  Page Header                                                      │
│  ┌─────────────────────────┐  ┌─────────────────────────────┐   │
│  │  New Product            │  │  [Cancel] [Save Product]    │   │
│  └─────────────────────────┘  └─────────────────────────────┘   │
├─────────────────────────────────────────────────────────────────┤
│  Form (max-width: 600px, centered)                              │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │  SKU *                    │ [________________________]     │ │
│  │  Name *                   │ [________________________]     │ │
│  │  Description              │ [________________________]     │ │
│  │                           │ [________________________]     │ │
│  │                           │ [________________________]     │ │
│  │  Reorder Level *          │ [___]  (min: 0, default: 0)    │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  Validation:                                                      │
│  - SKU: Required, max 50 chars, uppercase alphanumeric + hyphen  │
│  - Name: Required, max 200 chars                                 │
│  - Description: Optional, max 1000 chars                         │
│  - Reorder Level: Required, >= 0                                 │
└─────────────────────────────────────────────────────────────────┘
```

---

### 6.5 Screen 5: Edit Product

**Route:** `/Products/Edit/{id}`

**ViewModel:** `EditProductViewModel`
```csharp
public sealed record EditProductViewModel(
    int Id,
    string Sku,           // Read-only display
    string Name,
    string? Description,
    int ReorderLevel,
    bool IsActive,
    byte[] RowVersion     // Hidden field for concurrency
);
```

**Layout:** Same as Create but:
- SKU displayed as read-only (not editable)
- IsActive checkbox/toggle
- Hidden RowVersion field
- Button: [Deactivate] (if active) / [Activate] (if inactive) + [Save Changes]

**Deactivation Confirmation:**
```
┌─────────────────────────────────────────────────────────────────┐
│  Deactivate Product?                        [Cancel] [Confirm]  │
├─────────────────────────────────────────────────────────────────┤
│  Are you sure you want to deactivate "Dell XPS 15" (LAPTOP-001)?│
│                                                                 │
│  This will:                                                     │
│  • Hide the product from the active product list               │
│  • Prevent new stock movements from being recorded             │
│  • Preserve all historical movement records                    │
│  • The product can be reactivated later                        │
└─────────────────────────────────────────────────────────────────┘
```

---

## 7. Shared Components

### 7.1 Status Badge Component

```html
<!-- Shared/_StatusBadge.cshtml -->
@model (string Text, string Variant)  <!-- Variant: success, warning, danger, info, secondary -->
<span class="badge badge-@Model.Variant">@Model.Text</span>
```

```css
/* wwwroot/css/components.css */
.badge {
  display: inline-flex;
  align-items: center;
  padding: 0.25rem 0.5rem;
  font-size: var(--text-xs);
  font-weight: 600;
  border-radius: var(--radius);
  white-space: nowrap;
}
.badge-success { background: var(--success-light); color: var(--success); }
.badge-warning { background: var(--warning-light); color: var(--warning); }
.badge-danger  { background: var(--danger-light);  color: var(--danger); }
.badge-info    { background: var(--info-light);    color: var(--info); }
.badge-secondary { background: var(--gray-200); color: var(--gray-600); }
```

---

### 7.2 Empty State Component

```html
<!-- Shared/_EmptyState.cshtml -->
@model (string Icon, string Title, string? Description, string? ActionText, string? ActionUrl)
<div class="empty-state text-center py-5">
  <div class="empty-state-icon text-muted mb-3" style="font-size: 3rem;">@Model.Icon</div>
  <h4 class="text-gray-900 mb-2">@Model.Title</h4>
  @if (Model.Description != null) {
    <p class="text-gray-500 mb-4">@Model.Description</p>
  }
  @if (Model.ActionText != null && Model.ActionUrl != null) {
    <a href="@Model.ActionUrl" class="btn btn-primary">@Model.ActionText</a>
  }
</div>
```

---

### 7.3 Validation Summary

```html
<!-- Shared/_ValidationSummary.cshtml -->
@if (!ViewData.ModelState.IsValid)
{
    <div class="alert alert-warning alert-dismissible fade show" role="alert">
        <h5 class="alert-heading"><i class="bi bi-exclamation-triangle"></i> Please fix the following errors:</h5>
        <ul class="mb-0">
            @foreach (var error in ViewData.ModelState.Values.SelectMany(v => v.Errors))
            {
                <li>@error.ErrorMessage</li>
            }
        </ul>
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    </div>
}
```

---

### 7.4 Loading State

```html
<!-- Shared/_LoadingSpinner.cshtml -->
<div class="d-flex justify-content-center py-4">
  <div class="spinner-border text-primary" role="status">
    <span class="visually-hidden">Loading...</span>
  </div>
</div>
```

---

## 8. Forms & Validation UX

### 8.1 Field-Level Validation

```html
<div class="mb-3">
  <label for="Sku" class="form-label">SKU <span class="text-danger">*</span></label>
  <input type="text" class="form-control @(!ViewData.ModelState.IsValidField("Sku") ? "is-invalid" : "")"
         id="Sku" name="Sku" value="@Model.Sku" maxlength="50" required autocomplete="off" />
  <div class="invalid-feedback">
    @ViewData.ModelState["Sku"]?.Errors.FirstOrDefault()?.ErrorMessage
  </div>
  <div class="form-text">Uppercase letters, numbers, and hyphens only</div>
</div>
```

### 8.2 Submit States

```html
<button type="submit" class="btn btn-primary" id="submitBtn">
  <span class="spinner-border spinner-border-sm d-none" role="status"></span>
  <span class="btn-text">Save Product</span>
</button>

<script>
  document.querySelector('form').addEventListener('submit', function() {
    const btn = document.getElementById('submitBtn');
    btn.disabled = true;
    btn.querySelector('.spinner-border').classList.remove('d-none');
    btn.querySelector('.btn-text').textContent = 'Saving...';
  });
</script>
```

---

## 9. Notifications (Toast/TempData)

### 9.1 Toast Container (in _Layout.cshtml)

```html
<div class="toast-container position-fixed bottom-0 end-0 p-3" style="z-index: 1080;">
  @if (TempData["Success"] != null)
  {
    <partial name="_Toast" model="new ToastModel(TempData["Success"]!.ToString(), "success")" />
  }
  @if (TempData["Error"] != null)
  {
    <partial name="_Toast" model="new ToastModel(TempData["Error"]!.ToString(), "danger")" />
  }
  @if (TempData["Warning"] != null)
  {
    <partial name="_Toast" model="new ToastModel(TempData["Warning"]!.ToString(), "warning")" />
  }
</div>
```

### 9.2 Toast Partial

```html
<!-- Shared/_Toast.cshtml -->
@model ToastModel
<div class="toast align-items-center text-bg-@Model.Type border-0" role="alert" aria-live="assertive" aria-atomic="true" data-bs-delay="5000">
  <div class="d-flex">
    <div class="toast-body">@Model.Message</div>
    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
  </div>
</div>

<script>
  document.querySelectorAll('.toast').forEach(t => new bootstrap.Toast(t).show());
</script>
```

---

## 10. Responsive Breakpoints

| Breakpoint | Size | Layout Changes |
|------------|------|----------------|
| `xl` | ≥1200px | Full sidebar, 4-column metric cards |
| `lg` | 992-1199px | Full sidebar, 4-column metric cards |
| `md` | 768-991px | Collapsible sidebar, 2-column metric cards, table horizontal scroll |
| `sm` | 576-767px | Slide-over sidebar, 1-column metric cards, card-based list |
| `xs` | <576px | Full-width, stacked everything, simplified actions |

---

## 11. Accessibility Checklist

| Requirement | Implementation |
|-------------|----------------|
| Semantic HTML | `<main>`, `<nav>`, `<aside>`, `<header>`, `<section>`, `<article>` |
| Labels | `<label for="id">` for every input |
| Focus visible | Custom `:focus-visible` styles |
| Color contrast | WCAG AA (4.5:1) for text, 3:1 for UI elements |
| Keyboard nav | All interactive elements reachable via Tab |
| ARIA labels | `aria-label` on icon-only buttons |
| Live regions | `aria-live="polite"` for toasts |
| Skip link | `<a href="#main" class="skip-link">Skip to main content</a>` |
| Heading hierarchy | h1 → h2 → h3 properly nested |
| Form validation | `aria-invalid`, `aria-describedby` for errors |

---

## 12. Icons (Bootstrap Icons)

```html
<!-- Include in _Layout.cshtml head -->
<link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.0/font/bootstrap-icons.css">
```

| Icon | Usage | Class |
|------|-------|-------|
| `bi-box-seam` | Products | Navigation |
| `bi-speedometer2` | Dashboard | Navigation |
| `bi-plus-circle` | Create New | Buttons |
| `bi-pencil` | Edit | Actions |
| `bi-eye` | View Details | Actions |
| `bi-trash` | Deactivate | Actions |
| `bi-arrow-down-circle` | Stock In | Badge/Form |
| `bi-arrow-up-circle` | Stock Out | Badge/Form |
| `bi-search` | Search | Input |
| `bi-funnel` | Filter | Input |
| `bi-arrow-up-down` | Sort | Column headers |
| `bi-exclamation-triangle` | Warning/Low Stock | Badges/Alerts |
| `bi-check-circle` | Success/OK | Badges |
| `bi-x-circle` | Danger/Error | Badges |
| `bi-clock-history` | Movement History | Section header |

---

## 13. CSS Architecture

```
wwwroot/css/
├── site.css           # Main stylesheet (imports others)
├── variables.css      # CSS custom properties (colors, spacing, etc.)
├── reset.css          # Normalize/Reset
├── layout.css         # Sidebar, header, main, grid
├── components.css     # Cards, badges, buttons, forms, tables
├── utilities.css      # Spacing, visibility, text utilities
├── dashboard.css      # Dashboard-specific styles
├── products.css       # Product list/detail specific
└── print.css          # Print styles
```

**site.css imports:**
```css
@import "variables.css";
@import "reset.css";
@import "layout.css";
@import "components.css";
@import "utilities.css";
@import "dashboard.css";
@import "products.css";
```

---

## 14. JavaScript (Minimal)

```
wwwroot/js/
├── site.js            # Global initialization
├── sidebar.js         # Mobile sidebar toggle
├── validation.js      # Client-side validation enhancement
├── tooltips.js        # Bootstrap tooltip initialization
├── toasts.js          # Toast auto-dismiss
└── tables.js          # Table responsive helpers
```

**No complex SPA frameworks.** Only:
- Bootstrap 5 JS (dropdown, collapse, tooltip, toast)
- Minimal custom JS for UX enhancements

---

## 15. Next Steps

1. **Document 07**: Implementation Plan
2. Phase 2: Solution Setup
3. Phase 3: Domain Implementation
4. Phase 4: Infrastructure Implementation

---

*This document defines the complete UI/UX specification. All views must match these layouts and behaviors.*