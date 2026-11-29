using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using BookTracker.Web.Models;
using BookTracker.Web.Services;

namespace BookTracker.Web.Controllers;

public class HomeController : Controller
{
    private readonly IReaderDashboardService _dashboard;

    public HomeController(IReaderDashboardService dashboard) => _dashboard = dashboard;

    /// <summary>Visitantes: portada de la plataforma. Con sesión: panel principal del lector (UI-B-01).</summary>
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true &&
            long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            var vm = await _dashboard.GetAsync(userId, User.Identity.Name ?? string.Empty, cancellationToken);
            return View("Dashboard", vm);
        }

        return View();
    }

    public IActionResult Privacy() => RedirectToAction("Index", "Privacy");

    public IActionResult Credits() => RedirectToAction("Credits", "Privacy");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
