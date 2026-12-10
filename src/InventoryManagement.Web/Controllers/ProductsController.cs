namespace InventoryManagement.Web.Controllers;

using InventoryManagement.Application.Common;
using InventoryManagement.Application.Products.Commands;
using InventoryManagement.Application.Products.DTOs;
using InventoryManagement.Application.Products.Handlers;
using InventoryManagement.Application.Products.Queries;
using InventoryManagement.Application.StockMovements.Commands;
using InventoryManagement.Application.StockMovements.DTOs;
using InventoryManagement.Application.StockMovements.Handlers;
using InventoryManagement.Web.ViewModels.Products;
using Microsoft.AspNetCore.Mvc;

public class ProductsController : Controller
{
    private readonly GetProductsHandler _getProductsHandler;
    private readonly GetProductDetailsHandler _getProductDetailsHandler;
    private readonly CreateProductHandler _createProductHandler;
    private readonly UpdateProductHandler _updateProductHandler;
    private readonly DeactivateProductHandler _deactivateProductHandler;
    private readonly ActivateProductHandler _activateProductHandler;
    private readonly RecordStockMovementHandler _recordMovementHandler;

    public ProductsController(
        GetProductsHandler getProductsHandler,
        GetProductDetailsHandler getProductDetailsHandler,
        CreateProductHandler createProductHandler,
        UpdateProductHandler updateProductHandler,
        DeactivateProductHandler deactivateProductHandler,
        ActivateProductHandler activateProductHandler,
        RecordStockMovementHandler recordMovementHandler)
    {
        _getProductsHandler = getProductsHandler;
        _getProductDetailsHandler = getProductDetailsHandler;
        _createProductHandler = createProductHandler;
        _updateProductHandler = updateProductHandler;
        _deactivateProductHandler = deactivateProductHandler;
        _activateProductHandler = activateProductHandler;
        _recordMovementHandler = recordMovementHandler;
    }

    // GET: Products
    public async Task<IActionResult> Index(ProductListQuery query, CancellationToken ct)
    {
        var getProductsQuery = new GetProductsQuery(query);
        var result = await _getProductsHandler.Handle(getProductsQuery, ct);

        var viewModel = new ProductListViewModel(result, query);
        return View(viewModel);
    }

    // GET: Products/Details/5
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var query = new GetProductDetailsQuery(id);
        var result = await _getProductDetailsHandler.Handle(query, ct);

        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var viewModel = new ProductDetailsViewModel(
            result.Value!,
            new RecordMovementViewModel { ProductId = id }
        );

        return View(viewModel);
    }

    // GET: Products/Create
    public IActionResult Create()
    {
        return View(new CreateProductViewModel());
    }

    // POST: Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProductViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var request = new CreateProductRequest(vm.Sku, vm.Name, vm.Description, vm.ReorderLevel);
        var command = new CreateProductCommand(request);
        var result = await _createProductHandler.Handle(command, ct);

        if (!result.IsSuccess)
        {
            ModelState.AddModelError("", result.Error!);
            return View(vm);
        }

        TempData["Success"] = "Product created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Products/Edit/5
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var query = new GetProductDetailsQuery(id);
        var result = await _getProductDetailsHandler.Handle(query, ct);

        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var product = result.Value!;

        var viewModel = new EditProductViewModel
        {
            Id = product.Id,
            Sku = product.Sku,
            Name = product.Name,
            Description = product.Description,
            ReorderLevel = product.ReorderLevel,
            IsActive = product.IsActive,
            // Real token from the loaded entity, round-tripped through the
            // hidden field so EF's optimistic-concurrency check compares
            // against the version shown on this page. Passing an empty
            // array here made every save fail as a false conflict.
            RowVersion = product.RowVersion ?? Array.Empty<byte>()
        };

        return View(viewModel);
    }

    // POST: Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditProductViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var request = new UpdateProductRequest(
            vm.Id, vm.Name, vm.Description, vm.ReorderLevel, vm.IsActive, vm.RowVersion);
        var command = new UpdateProductCommand(request);
        var result = await _updateProductHandler.Handle(command, ct);

        if (!result.IsSuccess)
        {
            ModelState.AddModelError("", result.Error!);
            return View(vm);
        }

        TempData["Success"] = "Product updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST: Products/Deactivate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, byte[] rowVersion, CancellationToken ct)
    {
        var command = new DeactivateProductCommand(id, rowVersion);
        var result = await _deactivateProductHandler.Handle(command, ct);

        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Product deactivated successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Products/Activate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id, byte[] rowVersion, CancellationToken ct)
    {
        var command = new ActivateProductCommand(id, rowVersion);
        var result = await _activateProductHandler.Handle(command, ct);

        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Product activated successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Products/RecordMovement
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordMovement(RecordMovementViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            // Reload details to show validation errors
            var detailsQuery = new GetProductDetailsQuery(vm.ProductId);
            var detailsResult = await _getProductDetailsHandler.Handle(detailsQuery, ct);

            if (detailsResult.IsSuccess)
            {
                var viewModel = new ProductDetailsViewModel(detailsResult.Value!, vm);
                return View("Details", viewModel);
            }

            return RedirectToAction(nameof(Details), new { id = vm.ProductId });
        }

        var request = new RecordStockMovementRequest(vm.ProductId, vm.Type, vm.Quantity, vm.Note);
        var command = new RecordStockMovementCommand(request);
        var result = await _recordMovementHandler.Handle(command, ct);

        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Stock movement recorded successfully.";
        }

        return RedirectToAction(nameof(Details), new { id = vm.ProductId });
    }
}