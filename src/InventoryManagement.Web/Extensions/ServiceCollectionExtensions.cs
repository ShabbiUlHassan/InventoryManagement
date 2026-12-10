namespace InventoryManagement.Web.Extensions;

using InventoryManagement.Web.Filters;
using Microsoft.AspNetCore.Mvc;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services.AddScoped<ValidationFilter>();
        return services;
    }
}