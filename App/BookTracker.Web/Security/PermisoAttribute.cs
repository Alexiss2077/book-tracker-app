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
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IClock _clock;

    public DynamicPermissionAuthorizationHandler(IServiceScopeFactory scopeFactory, IClock clock)
    {
        _scopeFactory = scopeFactory;
        _clock = clock;
    }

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

        var utcNow = _clock.UtcNow;
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

        // Consultar dinámicamente en la BD los roles vigentes y permisos asignados
        var activeRoleIds = await db.UsuarioRol
            .Where(ur => ur.IdUsuario == userId &&
                         (ur.FechaExpiracion == null || ur.FechaExpiracion > utcNow))
            .Select(ur => ur.IdRol)
            .ToListAsync();

        if (activeRoleIds.Count == 0)
        {
            return;
        }

        // El rol ADMIN_SISTEMA concede acceso administrativo, salvo restricciones explícitas de privacidad/soporte
        var isSystemAdmin = await db.Rol
            .AnyAsync(r => activeRoleIds.Contains(r.IdRol) && r.CodigoRol == "ADMIN_SISTEMA");

        if (isSystemAdmin)
        {
            context.Succeed(requirement);
            return;
        }

        var isPrivacyOfficer = await db.Rol
            .AnyAsync(r => activeRoleIds.Contains(r.IdRol) && r.CodigoRol == "OFICIAL_PRIVACIDAD");

        if (isPrivacyOfficer && requirement.CodigoPermiso is "ARCO_RESOLVER" or "ARCO_VER_CONSENTIMIENTOS" or "AUD_CONSULTAR_BITACORA")
        {
            context.Succeed(requirement);
            return;
        }

        var hasPerm = await db.RolPermiso
            .Where(rp => activeRoleIds.Contains(rp.IdRol))
            .AnyAsync(rp => rp.IdPermisoNavigation.CodigoPermiso == requirement.CodigoPermiso &&
                            rp.IdPermisoNavigation.Estatus == "ACTIVO");

        if (hasPerm)
        {
            context.Succeed(requirement);
        }
    }
}
