using System.Security.Claims;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Route("Notifications")]
[Authorize]
public sealed class NotificationsController : Controller
{
    private readonly INotificationGamificationService _service;

    public NotificationsController(INotificationGamificationService service)
    {
        _service = service;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var vm = await _service.GetDashboardAsync(userId, cancellationToken);
        return View(vm);
    }

    [HttpPost("CreateReminder")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReminder(long? idHabitoLectura, long? idMetaLectura, long idCanalNotificacion, TimeOnly horaRecordatorio, string frecuencia, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _service.CreateReminderAsync(userId, idHabitoLectura, idMetaLectura, idCanalNotificacion, horaRecordatorio, frecuencia, cancellationToken);
        TempData[res.Succeeded ? "NotifNotice" : "NotifError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("ToggleReminder")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleReminder(long idRecordatorio, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _service.ToggleReminderAsync(userId, idRecordatorio, cancellationToken);
        TempData[res.Succeeded ? "NotifNotice" : "NotifError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("SetPreference")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPreference(long idCanalNotificacion, long idTipoEventoNotificacion, bool habilitado, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _service.SetPreferenceAsync(userId, idCanalNotificacion, idTipoEventoNotificacion, habilitado, cancellationToken);
        TempData[res.Succeeded ? "NotifNotice" : "NotifError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("EmitAlert")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmitAlert(string codigoEvento, string codigoCanal, string titulo, string mensaje, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _service.EmitNotificationAsync(userId, codigoEvento, codigoCanal, titulo, mensaje, cancellationToken);
        TempData[res.Succeeded ? "NotifNotice" : "NotifError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("MarkRead")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(long idNotificacion, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _service.MarkNotificationReadAsync(userId, idNotificacion, cancellationToken);
        TempData[res.Succeeded ? "NotifNotice" : "NotifError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("EvaluateAchievements")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EvaluateAchievements(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _service.EvaluateAndAwardAchievementsAsync(userId, cancellationToken);
        TempData[res.Succeeded ? "NotifNotice" : "NotifError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}
