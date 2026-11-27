using System.Security.Claims;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BookTracker.Web.Filters;

/// <summary>
/// Verifica si el usuario autenticado (con sesión real en BD) tiene pendiente aceptar una nueva versión del Aviso de Privacidad.
/// </summary>
public sealed class PrivacyReacceptanceFilter : IAsyncActionFilter
{
    public const string HttpContextItemKey = "RequiresPrivacyReacceptance";

    private readonly IPrivacyArcoService _privacyService;

    public PrivacyReacceptanceFilter(IPrivacyArcoService privacyService)
    {
        _privacyService = privacyService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var httpContext = context.HttpContext;
        var user = httpContext.User;

        if (HttpMethods.IsGet(httpContext.Request.Method) &&
            user.Identity?.IsAuthenticated == true &&
            user.HasClaim(c => c.Type == "bt:session_hash") &&
            long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            var path = httpContext.Request.Path.Value ?? string.Empty;
            var skip = path.StartsWith("/Security/", StringComparison.OrdinalIgnoreCase) ||
                       path.StartsWith("/Privacy/AcceptNewVersion", StringComparison.OrdinalIgnoreCase);

            if (!skip)
            {
                var pending = await _privacyService.GetActiveVersionRequiringConsentAsync(userId, httpContext.RequestAborted);
                if (pending is not null)
                {
                    httpContext.Items[HttpContextItemKey] = pending;
                }
            }
        }

        await next();
    }
}
