using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Infrastructure;
using BookTracker.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookTracker.Web.Controllers.Admin;

/// <summary>Indicadores del panel (UI-A-03 de AMSI 1.4). Cada bloque solo se calcula si el usuario tiene el permiso correspondiente.</summary>
public sealed record AdminKpis(
    int? UsuariosActivos,
    int? UsuariosDadosDeBaja,
    int? BloqueosVigentes,
    int? UsuariosCon2fa,
    int? SesionesActivas,
    int? EventosAuditadosHoy,
    IReadOnlyList<AdminAuditEvent> EventosRecientes,
    string MotorActivo);

public sealed record AdminAuditEvent(DateTime FechaLocal, string Usuario, string Operacion, string Tabla, long IdRegistro);

[Route("Admin")]
[Authorize]
public sealed class AdminController : Controller
{
    private readonly IAuthorizationService _auth;
    private readonly BookTrackerContext _db;
    private readonly IOptionsMonitor<HotSwapOptions> _hotSwap;

    public AdminController(IAuthorizationService auth, BookTrackerContext db, IOptionsMonitor<HotSwapOptions> hotSwap)
    {
        _auth = auth;
        _db = db;
        _hotSwap = hotSwap;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        // AdminAreaAuthorizationFilter ya exige un permiso de personal; aquí solo se muestran las entidades que el usuario puede abrir
        var granted = await AdminAreaAccess.GetGrantedPermissionsAsync(_auth, User, HttpContext);
        ViewData["CanHotSwap"] = granted.Contains("SEC_GESTION_USUARIOS");
        ViewData["Kpis"] = await BuildKpisAsync(granted, ct);
        return View("~/Views/Admin/Index.cshtml", AdminAreaAccess.VisibleSubmodules(granted));
    }

    private async Task<AdminKpis> BuildKpisAsync(IReadOnlySet<string> granted, CancellationToken ct)
    {
        var nowUtc = DateTime.UtcNow;
        var security = granted.Contains("SEC_GESTION_USUARIOS");
        var audit = granted.Contains("AUD_CONSULTAR_BITACORA");

        int? activos = null, bajas = null, bloqueos = null, con2fa = null, sesiones = null, eventosHoy = null;
        IReadOnlyList<AdminAuditEvent> recientes = [];

        if (security)
        {
            activos = await _db.Usuario.CountAsync(ct);
            bajas = await _db.Usuario.IgnoreQueryFilters().CountAsync(u => u.Estatus == "INACTIVO", ct);
            bloqueos = await _db.BloqueoCuenta.CountAsync(b => b.FechaDesbloqueo == null || b.FechaDesbloqueo > nowUtc, ct);
            con2fa = await _db.Metodo2fa.Where(m => m.Confirmado).Select(m => m.IdUsuario).Distinct().CountAsync(ct);
            sesiones = await _db.SesionUsuario.CountAsync(s => s.FechaCierre == null && s.FechaExpiracion > nowUtc, ct);
        }

        if (audit)
        {
            var todayLocal = MexicoTime.ToLocal(nowUtc).Date;
            var startUtc = MexicoTime.ToUtc(DateTime.SpecifyKind(todayLocal, DateTimeKind.Unspecified));
            eventosHoy = await _db.AuditoriaTransaccion.CountAsync(a => a.FechaOperacion >= startUtc, ct);
            var rows = await _db.AuditoriaTransaccion.AsNoTracking()
                .OrderByDescending(a => a.IdAuditoriaTransaccion)
                .Take(6)
                .Select(a => new { a.FechaOperacion, a.TipoOperacion, a.NombreTabla, a.IdRegistroAfectado, Usuario = a.IdUsuarioNavigation != null ? a.IdUsuarioNavigation.NombreUsuario : null })
                .ToListAsync(ct);
            recientes = rows.Select(r => new AdminAuditEvent(MexicoTime.ToLocal(r.FechaOperacion), r.Usuario ?? "sistema", r.TipoOperacion, r.NombreTabla, r.IdRegistroAfectado)).ToList();
        }

        var motor = _hotSwap.CurrentValue.ActiveProvider == HotSwapOptions.SqlServerEngine ? "SQL Server 2022" : "PostgreSQL 18";
        return new AdminKpis(activos, bajas, bloqueos, con2fa, sesiones, eventosHoy, recientes, motor);
    }
}
