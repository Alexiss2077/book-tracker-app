using System.Reflection;
using System.Text.RegularExpressions;
using BookTracker.Web.Data;
using BookTracker.Web.Data.Interceptors;
using BookTracker.Web.Infrastructure;
using BookTracker.Web.Security;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace BookTracker.Web.Controllers.Admin;

public sealed record BajasResumenItem(AdminEntityNavItem Entity, int Inactivos);

public sealed record BajasFila(long Id, IReadOnlyList<string> Valores, string EliminadoPor, string FechaEliminacion);

public sealed record BajasListaViewModel(
    AdminEntityNavItem Entity,
    IReadOnlyList<string> Columnas,
    IReadOnlyList<BajasFila> Filas,
    int Total,
    int Page,
    int TotalPages,
    bool PuedeReactivar);

/// <summary>
/// Registros dados de baja (baja lógica, estatus = 'INACTIVO') de las 100 tablas.
/// El filtro global de EF Core los oculta de toda la app; aquí el personal autorizado los consulta y los reactiva.
/// Cada tabla exige el mismo permiso efectivo que su CRUD (<see cref="AdminAreaAccess.CanOpen"/>).
/// La reactivación queda en auditoria_transaccion como UPDATE (estatus INACTIVO → ACTIVO).
/// </summary>
[Route("Admin/Bajas")]
[Authorize]
public sealed class BajasController : Controller
{
    private const int PageSize = 20;
    private const string EntityNamespace = "BookTracker.Web.Models";

    private static readonly HashSet<string> AuditColumns = new(StringComparer.Ordinal)
    {
        "CreadoPor", "FechaCreacion", "ModificadoPor", "FechaModificacion", "EliminadoPor", "FechaEliminacion", "Estatus"
    };

    private static readonly MethodInfo CountMethod = typeof(BajasController).GetMethod(nameof(CountInactiveAsync), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo PageMethod = typeof(BajasController).GetMethod(nameof(LoadPageAsync), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo FindMethod = typeof(BajasController).GetMethod(nameof(FindInactiveAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private readonly BookTrackerContext _db;
    private readonly IAuthorizationService _auth;
    private readonly IAuditUserResolver _users;

    public BajasController(BookTrackerContext db, IAuthorizationService auth, IAuditUserResolver users)
    {
        _db = db;
        _auth = auth;
        _users = users;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var granted = await AdminAreaAccess.GetGrantedPermissionsAsync(_auth, User, HttpContext);
        if (!AdminAreaAccess.HasStaffAccess(granted))
        {
            return Forbid();
        }

        var resumen = new List<BajasResumenItem>();
        foreach (var entity in AdminCatalogRegistry.Submodules.SelectMany(s => s.Entities).Where(e => AdminAreaAccess.CanOpen(e, granted)))
        {
            if (ResolveEntityType(entity) is { } type)
            {
                var count = await (Task<int>)CountMethod.MakeGenericMethod(type.ClrType).Invoke(null, [_db, ct])!;
                resumen.Add(new BajasResumenItem(entity, count));
            }
        }

        return View("~/Views/Admin/Bajas/Index.cshtml", resumen);
    }

    [HttpGet("{entidad}")]
    public async Task<IActionResult> Lista(string entidad, int page = 1, CancellationToken ct = default)
    {
        var (entity, type, denied) = await ResolveAsync(entidad);
        if (denied is not null)
        {
            return denied;
        }

        var pk = type!.FindPrimaryKey()!.Properties[0];
        var columnas = type.GetProperties()
            .Where(p => !p.IsPrimaryKey() && !AuditColumns.Contains(p.Name) && !AuditSaveChangesInterceptor.IsSecretColumn(p.GetColumnName()))
            .Take(4)
            .ToList();

        var total = await (Task<int>)CountMethod.MakeGenericMethod(type.ClrType).Invoke(null, [_db, ct])!;
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var rows = await (Task<List<object>>)PageMethod.MakeGenericMethod(type.ClrType)
            .Invoke(null, [_db, pk.Name, (page - 1) * PageSize, PageSize, ct])!;

        var filas = new List<BajasFila>();
        foreach (var row in rows)
        {
            var entry = _db.Entry(row);
            var eliminadoPor = entry.Property("EliminadoPor").CurrentValue as long?;
            var fecha = entry.Property("FechaEliminacion").CurrentValue as DateTime?;
            filas.Add(new BajasFila(
                Convert.ToInt64(entry.Property(pk.Name).CurrentValue),
                columnas.Select(c => FormatValue(entry.Property(c.Name).CurrentValue)).ToList(),
                await _users.ResolveAsync(eliminadoPor, ct),
                MexicoTime.Format(fecha, "dd/MM/yyyy HH:mm")));
        }

        var puedeReactivar = !entity!.IsSecretReadOnly && IsLongKey(type);
        return View("~/Views/Admin/Bajas/Lista.cshtml", new BajasListaViewModel(
            entity, columnas.Select(c => Humanize(c.Name)).ToList(), filas, total, page, totalPages, puedeReactivar));
    }

    [HttpPost("{entidad}/Reactivar/{id:long}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivar(string entidad, long id, CancellationToken ct)
    {
        var (entity, type, denied) = await ResolveAsync(entidad);
        if (denied is not null)
        {
            return denied;
        }

        if (entity!.IsSecretReadOnly || !IsLongKey(type!))
        {
            return Forbid();
        }

        var pk = type!.FindPrimaryKey()!.Properties[0];
        var record = await (Task<object?>)FindMethod.MakeGenericMethod(type.ClrType).Invoke(null, [_db, pk.Name, id, ct])!;
        if (record is null)
        {
            TempData["BajasError"] = $"El registro {id} de {entity.TableName} ya no está dado de baja.";
            return RedirectToAction(nameof(Lista), new { entidad = entity.ControllerName });
        }

        _db.Entry(record).Property("Estatus").CurrentValue = AuditSaveChangesInterceptor.ActiveStatus;
        try
        {
            await _db.SaveChangesAsync(ct);
            TempData["BajasOk"] = $"Registro {id} de {entity.TableName} reactivado. El cambio quedó en la auditoría.";
        }
        catch (DbUpdateException)
        {
            // Por ejemplo, otro registro activo ya ocupa el mismo valor único (nombre de usuario, correo, ISBN…)
            TempData["BajasError"] = $"No se pudo reactivar el registro {id} de {entity.TableName}: " +
                                     "otro registro activo ya usa alguno de sus valores únicos o una de sus llaves foráneas no es válida.";
        }

        return RedirectToAction(nameof(Lista), new { entidad = entity.ControllerName });
    }

    private async Task<(AdminEntityNavItem? Entity, IEntityType? Type, IActionResult? Denied)> ResolveAsync(string entidad)
    {
        var entity = AdminCatalogRegistry.FindByController(entidad);
        var type = entity is null ? null : ResolveEntityType(entity);
        if (entity is null || type is null)
        {
            return (null, null, NotFound());
        }

        var granted = await AdminAreaAccess.GetGrantedPermissionsAsync(_auth, User, HttpContext);
        return AdminAreaAccess.CanOpen(entity, granted) ? (entity, type, null) : (null, null, Forbid());
    }

    private IEntityType? ResolveEntityType(AdminEntityNavItem entity)
    {
        var type = _db.Model.GetEntityTypes().FirstOrDefault(t =>
            t.ClrType.Namespace == EntityNamespace &&
            string.Equals(t.ClrType.Name, entity.ControllerName, StringComparison.Ordinal));
        return type?.FindProperty("Estatus") is null || type.FindPrimaryKey() is null ? null : type;
    }

    private static bool IsLongKey(IEntityType type) =>
        type.FindPrimaryKey() is { Properties: [{ ClrType: var t }] } && t == typeof(long);

    private static IQueryable<T> Inactive<T>(BookTrackerContext db) where T : class =>
        db.Set<T>().IgnoreQueryFilters()
            .Where(e => EF.Property<string>(e, "Estatus") == AuditSaveChangesInterceptor.InactiveStatus);

    private static Task<int> CountInactiveAsync<T>(BookTrackerContext db, CancellationToken ct) where T : class =>
        Inactive<T>(db).CountAsync(ct);

    private static async Task<List<object>> LoadPageAsync<T>(BookTrackerContext db, string pkName, int skip, int take, CancellationToken ct) where T : class =>
        (await Inactive<T>(db)
            .AsNoTracking()
            .OrderByDescending(e => EF.Property<DateTime?>(e, "FechaEliminacion"))
            .ThenByDescending(e => EF.Property<long>(e, pkName))
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct))
        .Cast<object>()
        .ToList();

    private static async Task<object?> FindInactiveAsync<T>(BookTrackerContext db, string pkName, long id, CancellationToken ct) where T : class =>
        await Inactive<T>(db).FirstOrDefaultAsync(e => EF.Property<long>(e, pkName) == id, ct);

    private static string FormatValue(object? value) => value switch
    {
        null => "—",
        DateTime dt => MexicoTime.Format(dt, "dd/MM/yyyy HH:mm"),
        DateOnly d => d.ToString("dd/MM/yyyy"),
        bool b => b ? "Sí" : "No",
        string s when s.Length > 60 => s[..57] + "…",
        _ => Convert.ToString(value, System.Globalization.CultureInfo.CurrentCulture) ?? "—"
    };

    private static readonly Dictionary<string, string> Accents = new(StringComparer.OrdinalIgnoreCase)
    {
        ["descripcion"] = "descripción", ["titulo"] = "título", ["codigo"] = "código", ["ultimo"] = "último",
        ["ultima"] = "última", ["numero"] = "número", ["pagina"] = "página", ["paginas"] = "páginas",
        ["calificacion"] = "calificación", ["contrasena"] = "contraseña", ["sesion"] = "sesión",
        ["publicacion"] = "publicación", ["edicion"] = "edición", ["notificacion"] = "notificación",
        ["genero"] = "género", ["resena"] = "reseña", ["reunion"] = "reunión", ["direccion"] = "dirección",
        ["telefono"] = "teléfono", ["ano"] = "año", ["capitulo"] = "capítulo", ["categoria"] = "categoría",
        ["pais"] = "país", ["biografia"] = "biografía", ["metodo"] = "método", ["ubicacion"] = "ubicación",
        ["condicion"] = "condición", ["duracion"] = "duración", ["informacion"] = "información", ["version"] = "versión",
        ["posicion"] = "posición", ["accion"] = "acción", ["operacion"] = "operación", ["minimo"] = "mínimo",
        ["maximo"] = "máximo", ["dia"] = "día", ["dias"] = "días", ["periodo"] = "período", ["tematica"] = "temática",
        ["critica"] = "crítica", ["adquisicion"] = "adquisición", ["sincronizacion"] = "sincronización",
        ["exportacion"] = "exportación", ["tamano"] = "tamaño", ["linea"] = "línea", ["unico"] = "único",
        ["publico"] = "público", ["valoracion"] = "valoración", ["observacion"] = "observación", ["razon"] = "razón",
        ["ultimos"] = "últimos", ["expiracion"] = "expiración", ["emision"] = "emisión", ["recepcion"] = "recepción", ["isbn10"] = "ISBN-10", ["isbn13"] = "ISBN-13", ["id"] = "id"
    };

    /// <summary><c>NombreUsuario</c> → <c>Nombre usuario</c>.</summary>
    private static string Humanize(string propertyName)
    {
        var words = Regex.Split(propertyName, "(?<=[a-z0-9])(?=[A-Z])")
            .Select(w => Accents.TryGetValue(w, out var a) ? a : w.ToLowerInvariant())
            .ToList();
        var text = string.Join(' ', words);
        return char.ToUpperInvariant(text[0]) + text[1..];
    }
}
