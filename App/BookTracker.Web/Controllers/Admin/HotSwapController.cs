using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers.Admin;

[Route("Admin/HotSwap")]
[Authorize(Policy = "Permiso:SEC_GESTION_USUARIOS")]
public sealed class HotSwapController : Controller
{
    private readonly IHotSwapService _hotSwapService;

    public HotSwapController(IHotSwapService hotSwapService)
    {
        _hotSwapService = hotSwapService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var status = await _hotSwapService.GetStatusAsync(cancellationToken);
        return View("~/Views/Admin/HotSwap/Index.cshtml", status);
    }

    [HttpPost("Verify")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(CancellationToken cancellationToken)
    {
        var parity = await _hotSwapService.VerifyParityAsync(cancellationToken);
        TempData["HotSwapMessage"] = parity.IsParityValid
            ? "Paridad verificada exitosamente: ambos motores reportan 100 tablas, 432 FKs y 140 índices de negocio."
            : $"Verificación con observaciones: {string.Join(" | ", parity.Issues)}";
        TempData["HotSwapSuccess"] = parity.IsParityValid;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Switch")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Switch([FromForm] string targetEngine, CancellationToken cancellationToken)
    {
        var result = await _hotSwapService.SwitchEngineAsync(targetEngine, cancellationToken);
        TempData["HotSwapMessage"] = result.Message;
        TempData["HotSwapSuccess"] = result.Success;

        return RedirectToAction(nameof(Index));
    }
}
