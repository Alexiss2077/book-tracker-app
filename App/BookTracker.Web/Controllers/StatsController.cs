using System.Security.Claims;
using BookTracker.Web.Security;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Route("Stats")]
[Authorize]
public sealed class StatsController : Controller
{
    private readonly IStatsSyncService _statsService;
    private readonly IAuthorizationService _authorizationService;

    public StatsController(IStatsSyncService statsService, IAuthorizationService authorizationService)
    {
        _statsService = statsService;
        _authorizationService = authorizationService;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");

        var canViewGlobal = (await _authorizationService.AuthorizeAsync(User, "Permiso:AUD_CONSULTAR_BITACORA")).Succeeded;
        var vm = await _statsService.GetDashboardAsync(userId, includeAlgebraQueries: canViewGlobal, cancellationToken);
        vm.CanViewGlobalQueries = canViewGlobal;
        return View(vm);
    }

    [HttpGet("RelationalAlgebra")]
    [Permiso("AUD_CONSULTAR_BITACORA")]
    public async Task<IActionResult> RelationalAlgebra(CancellationToken cancellationToken)
    {
        var model = await _statsService.ExecuteAll10RelationalAlgebraQueriesAsync(cancellationToken);
        return View(model);
    }

    [HttpPost("Consolidate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Consolidate(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _statsService.ConsolidateStatsAsync(userId, cancellationToken);
        TempData[res.Succeeded ? "StatsNotice" : "StatsError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("DownloadReport")]
    public async Task<IActionResult> DownloadReport(string format = "JSON", CancellationToken cancellationToken = default)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var file = await _statsService.GenerateReportFileAsync(userId, format, cancellationToken);
        if (file is null) return NotFound();
        return File(file.Value.Bytes, file.Value.ContentType, file.Value.FileName);
    }

    [HttpPost("SyncDevice")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncDevice(long idDispositivoUsuario, string tipoSincronizacion, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _statsService.SyncDeviceAsync(userId, idDispositivoUsuario, tipoSincronizacion, cancellationToken);
        TempData[res.Succeeded ? "StatsNotice" : "StatsError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}
