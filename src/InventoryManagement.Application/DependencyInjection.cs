namespace InventoryManagement.Application;

using FluentValidation;
using InventoryManagement.Application.Products.Handlers;
using InventoryManagement.Application.StockMovements.Handlers;
using InventoryManagement.Application.Dashboard.Handlers;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Validators
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Handlers - Commands
        services.AddScoped<CreateProductHandler>();
        services.AddScoped<UpdateProductHandler>();
        services.AddScoped<DeactivateProductHandler>();
        services.AddScoped<ActivateProductHandler>();
        services.AddScoped<RecordStockMovementHandler>();

        // Handlers - Queries
        services.AddScoped<GetProductsHandler>();
        services.AddScoped<GetProductDetailsHandler>();
        services.AddScoped<GetMovementHistoryHandler>();
        services.AddScoped<GetDashboardSummaryHandler>();

        return services;
    }
}