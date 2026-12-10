namespace InventoryManagement.Web.Filters;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

public class ValidationFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        // Only short-circuit API controllers with a JSON 400. For MVC (views)
        // controllers, let the action handle ModelState and re-render the view
        // with validation errors (e.g. ProductsController.RecordMovement/Create/Edit).
        if (!context.ActionDescriptor.EndpointMetadata.OfType<ApiControllerAttribute>().Any())
            return;

        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(err => err.ErrorMessage))
                .ToList();

            context.Result = new BadRequestObjectResult(new
            {
                Success = false,
                Errors = errors
            });
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}