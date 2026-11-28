using System.Security.Claims;
using BookTracker.Web.Data;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Security;

/// <summary>
/// Atributo RBAC dinámico basado en los permisos de la base de datos (rol, permiso, rol_permiso, usuario_rol).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class PermisoAttribute : AuthorizeAttribute
{
    public PermisoAttribute(string codigoPermiso)
    {
        CodigoPermiso = codigoPermiso;
        Policy = $"Permiso:{codigoPermiso}";
    }

    public string CodigoPermiso { get; }
}

public sealed class PermisoRequirement : IAuthorizationRequirement
{
    public PermisoRequirement(string codigoPermiso) => CodigoPermiso = codigoPermiso;
    public string CodigoPermiso { get; }
}

public sealed class DynamicPermissionAuthorizationHandler : AuthorizationHandler<PermisoRequirement>
{
    private const string CacheKeyPrefix = "bt:rbac:";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IClock _clock;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public DynamicPermissionAuthorizationHandler(IServiceScopeFactory scopeFactory, IClock clock, IHttpContextAccessor httpContextAccessor)
    {
        _scopeFactory = scopeFactory;
        _clock = clock;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>Roles vigentes y permisos activos del usuario, leídos de la base una sola vez por petición.</summary>
    private sealed record UserGrants(bool IsSystemAdmin, HashSet<string> Permissions);

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermisoRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        // Entornos de prueba sin sesión de BD (TestAuthHandler / AdminTestAuthHandler)
        var hasDbSession = context.User.HasClaim(c => c.Type == "bt:session_hash");
        if (!hasDbSession)
        {
            if (context.User.IsInRole("ADMIN_SISTEMA") ||
                context.User.HasClaim("permiso", requirement.CodigoPermiso))
            {
                context.Succeed(requirement);
            }
            return;
        }

        var rawUserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(rawUserId, out var userId))
        {
            return;
        }

        var grants = await GetGrantsAsync(userId);

        // El rol ADMIN_SISTEMA concede acceso administrativo, salvo restricciones explícitas de privacidad/soporte
        if (grants.IsSystemAdmin || grants.Permissions.Contains(requirement.CodigoPermiso))
        {
            context.Succeed(requirement);
        }
    }

    /// <summary>
    /// Consulta dinámicamente en la BD los roles vigentes y los permisos asignados (rol, permiso, rol_permiso, usuario_rol).
    /// El resultado se guarda en HttpContext.Items: una página que revisa varios permisos (menú, panel) hace una sola consulta.
    /// </summary>
    private async Task<UserGrants> GetGrantsAsync(long userId)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var cacheKey = CacheKeyPrefix + userId;
        if (httpContext?.Items[cacheKey] is UserGrants cached)
        {
            return cached;
        }

        var utcNow = _clock.UtcNow;
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

        var activeRoleIds = await db.UsuarioRol
            .Where(ur => ur.IdUsuario == userId &&
                         (ur.FechaExpiracion == null || ur.FechaExpiracion > utcNow))
            .Select(ur => ur.IdRol)
            .ToListAsync();

        var grants = new UserGrants(false, new HashSet<string>(StringComparer.Ordinal));
        if (activeRoleIds.Count > 0)
        {
            var isSystemAdmin = await db.Rol
                .AnyAsync(r => activeRoleIds.Contains(r.IdRol) && r.CodigoRol == "ADMIN_SISTEMA");

            var permissions = await db.RolPermiso
                .Where(rp => activeRoleIds.Contains(rp.IdRol) && rp.IdPermisoNavigation.Estatus == "ACTIVO")
                .Select(rp => rp.IdPermisoNavigation.CodigoPermiso)
                .Distinct()
                .ToListAsync();

            grants = new UserGrants(isSystemAdmin, new HashSet<string>(permissions, StringComparer.Ordinal));
        }

        if (httpContext is not null)
        {
            httpContext.Items[cacheKey] = grants;
        }
        return grants;
    }
}
