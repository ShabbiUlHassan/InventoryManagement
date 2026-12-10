namespace InventoryManagement.Application.Dashboard.Queries;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Dashboard.DTOs;
using InventoryManagement.Application.Products.Queries;

public sealed record GetDashboardSummaryQuery : IQuery<DashboardSummaryDto>;