using DriverPlatform.Application.Content;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DriverPlatform.Api.Extensions;

/// <summary>
/// A public action visitors cannot use while the website is in maintenance mode (503). Signed-in
/// staff still can, so the office can try the site before opening it again.
/// </summary>
public sealed class ClosedDuringMaintenanceAttribute() : TypeFilterAttribute(typeof(Filter))
{
    private sealed class Filter(ISiteStatusService status) : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (context.HttpContext.User.Identity?.IsAuthenticated != true)
            {
                await status.EnsureOpenAsync(context.HttpContext.RequestAborted);
            }
            await next();
        }
    }
}
