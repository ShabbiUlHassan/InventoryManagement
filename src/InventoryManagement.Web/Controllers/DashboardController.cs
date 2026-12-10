namespace InventoryManagement.Web.Controllers;

using InventoryManagement.Application.Dashboard.Handlers;
using InventoryManagement.Application.Dashboard.Queries;
using InventoryManagement.Web.ViewModels.Dashboard;
using Microsoft.AspNetCore.Mvc;

public class DashboardController : Controller
{
    private readonly GetDashboardSummaryHandler _handler;

    public DashboardController(GetDashboardSummaryHandler handler)
    {
        _handler = handler;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var query = new GetDashboardSummaryQuery();
        var result = await _handler.Handle(query, ct);

        var viewModel = new DashboardViewModel(result);
        return View(viewModel);
    }
}