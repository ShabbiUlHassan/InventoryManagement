namespace InventoryManagement.Web.ViewModels.Dashboard;

using InventoryManagement.Application.Dashboard.DTOs;

public sealed record DashboardViewModel(
    DashboardSummaryDto Summary
);