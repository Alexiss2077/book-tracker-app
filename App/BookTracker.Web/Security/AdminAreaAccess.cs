using System.Security.Claims;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BookTracker.Web.Security;

/// <summary>
/// Reglas de acceso al panel administrativo (/Admin) y a sus 100 CRUD generados por scaffolding.
/// Los permisos de lector (BIB_*, LEC_*, COM_*, HAB_*, GAM_*, CLU_CREAR_CLUB) sirven para los módulos
/// propios del usuario, pero NO dan acceso a los CRUD administrativos, que exponen registros de todos
/// los usuarios. Separación de funciones (TLI 6.6) y prevención de acceso ilícito (Art. 211 bis 1 CPF).
/// </summary>
public static class AdminAreaAccess
{
    /// <summary>Permisos de personal (administración, privacidad, auditoría, curaduría y moderación).</summary>
    public static readonly string[] StaffPermissions =
    [
        "SEC_GESTION_USUARIOS",
        "SEC_GESTION_SESIONES",
        "SEC_DESBLOQUEO_CUENTA",
        "ARCO_RESOLVER",
        "ARCO_VER_CONSENTIMIENTOS",
        "AUD_CONSULTAR_BITACORA",
        "CAT_EDITAR_LIBRO",
        "CAT_GESTION_AUTORES",
        "CLU_MODERAR_FORO"
    ];

    /// <summary>
    /// Permiso efectivo para abrir el CRUD administrativo de una entidad:
    /// - Permisos de personal: se respetan tal cual.
    /// - CAT_CREAR_LIBRO: editar el catálogo compartido exige CAT_EDITAR_LIBRO (curador o administrador).
    /// - Permisos de lector: solo el administrador del sistema (SEC_GESTION_USUARIOS).
    /// </summary>
    public static string RequiredPermissionFor(AdminEntityNavItem entity) =>
        StaffPermissions.Contains(entity.PermissionCode, StringComparer.Ordinal)
            ? entity.PermissionCode
            : entity.PermissionCode == "CAT_CREAR_LIBRO" ? "CAT_EDITAR_LIBRO" : "SEC_GESTION_USUARIOS";

    private const string GrantedCacheKey = "bt:admin-granted-permissions";

    /// <summary>
    /// Permisos efectivos del usuario (evaluados con las mismas políticas RBAC de la app).
    /// Si se pasa el HttpContext, el resultado se guarda durante la petición para no repetir consultas.
    /// </summary>
    public static async Task<HashSet<string>> GetGrantedPermissionsAsync(IAuthorizationService auth, ClaimsPrincipal user, HttpContext? httpContext = null)
    {
        if (httpContext?.Items[GrantedCacheKey] is HashSet<string> cached)
        {
            return cached;
        }

        var granted = new HashSet<string>(StringComparer.Ordinal);
        if (user.Identity?.IsAuthenticated != true)
        {
            return granted;
        }

        foreach (var code in AdminCatalogRegistry.AllPermissionCodes)
        {
            if ((await auth.AuthorizeAsync(user, null, $"Permiso:{code}")).Succeeded)
            {
                granted.Add(code);
            }
        }

        if (httpContext is not null)
        {
            httpContext.Items[GrantedCacheKey] = granted;
        }
        return granted;
    }

    public static bool HasStaffAccess(IReadOnlySet<string> granted) =>
        StaffPermissions.Any(granted.Contains);

    public static bool CanOpen(AdminEntityNavItem entity, IReadOnlySet<string> granted) =>
        granted.Contains(entity.PermissionCode) && granted.Contains(RequiredPermissionFor(entity));

    /// <summary>Submódulos filtrados a las entidades que el usuario puede abrir.</summary>
    public static IReadOnlyList<AdminSubmoduleGroup> VisibleSubmodules(IReadOnlySet<string> granted) =>
        AdminCatalogRegistry.Submodules
            .Select(g => g with { Entities = g.Entities.Where(e => CanOpen(e, granted)).ToList() })
            .Where(g => g.Entities.Count > 0)
            .ToList();
}

/// <summary>
/// Filtro global: protege /Admin y los 100 CRUD administrativos con el permiso efectivo de <see cref="AdminAreaAccess"/>.
/// Se suma al [Authorize(Policy = "Permiso:...")] que ya tiene cada controlador.
/// </summary>
public sealed class AdminAreaAuthorizationFilter : IAsyncAuthorizationFilter
{
    private readonly IAuthorizationService _auth;

    public AdminAreaAuthorizationFilter(IAuthorizationService auth) => _auth = auth;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor action)
        {
            return;
        }

        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            return; // [Authorize] del controlador se encarga del desafío de inicio de sesión
        }

        // AdminController/HotSwapController viven en *.Controllers.Admin; los 100 CRUD generados, en *.Controllers_Admin
        var ns = action.ControllerTypeInfo.Namespace ?? string.Empty;
        var isAdminNamespace = ns.EndsWith(".Controllers.Admin", StringComparison.Ordinal) ||
                               ns.EndsWith(".Controllers_Admin", StringComparison.Ordinal);

        if (isAdminNamespace && action.ControllerName == "Admin")
        {
            var granted = await AdminAreaAccess.GetGrantedPermissionsAsync(_auth, user, context.HttpContext);
            if (!AdminAreaAccess.HasStaffAccess(granted))
            {
                context.Result = new ForbidResult();
            }
            return;
        }

        var entity = AdminCatalogRegistry.FindByController(action.ControllerName);
        if (entity is null || !isAdminNamespace)
        {
            return;
        }

        var required = AdminAreaAccess.RequiredPermissionFor(entity);
        if (!(await _auth.AuthorizeAsync(user, null, $"Permiso:{required}")).Succeeded)
        {
            context.Result = new ForbidResult();
        }
    }
}
