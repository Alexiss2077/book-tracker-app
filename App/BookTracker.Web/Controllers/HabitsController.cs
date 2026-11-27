using System.Security.Claims;
using BookTracker.Web.Models.Reading;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Route("Habits")]
[Authorize]
public sealed class HabitsController : Controller
{
    private readonly IHabitGoalService _habitService;

    public HabitsController(IHabitGoalService habitService)
    {
        _habitService = habitService;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var vm = await _habitService.GetDashboardAsync(userId, cancellationToken);
        return View(vm);
    }

    [HttpPost("CreateMeta")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMeta(CreateMetaViewModel newMeta, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (!ModelState.IsValid)
        {
            var vm = await _habitService.GetDashboardAsync(userId, cancellationToken);
            vm.NewMeta = newMeta;
            return View("Index", vm);
        }

        var res = await _habitService.CreateMetaAsync(userId, newMeta, cancellationToken);
        TempData[res.Succeeded ? "HabitNotice" : "HabitError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("AddMetaProgress")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMetaProgress(long idMetaLectura, int incremento, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _habitService.AddMetaProgressAsync(userId, idMetaLectura, incremento, cancellationToken);
        TempData[res.Succeeded ? "HabitNotice" : "HabitError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("CloseMeta")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseMeta(long idMetaLectura, string estadoFinal, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _habitService.CloseMetaAsync(userId, idMetaLectura, estadoFinal, cancellationToken);
        TempData[res.Succeeded ? "HabitNotice" : "HabitError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("CreateHabito")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateHabito(CreateHabitoViewModel newHabito, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (!ModelState.IsValid)
        {
            var vm = await _habitService.GetDashboardAsync(userId, cancellationToken);
            vm.NewHabito = newHabito;
            return View("Index", vm);
        }

        var res = await _habitService.CreateHabitoAsync(userId, newHabito, cancellationToken);
        TempData[res.Succeeded ? "HabitNotice" : "HabitError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("LogHabit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LogHabit(long idHabitoLectura, int minutosRegistrados, DateOnly? fecha, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _habitService.LogHabitAsync(userId, idHabitoLectura, minutosRegistrados, fecha, cancellationToken);
        TempData[res.Succeeded ? "HabitNotice" : "HabitError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}
