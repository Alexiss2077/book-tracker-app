using System.Security.Claims;
using BookTracker.Web.Models.Privacy;
using BookTracker.Web.Security;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Route("Privacy")]
public sealed class PrivacyController : Controller
{
    private readonly IPrivacyArcoService _privacyService;
    private readonly IAuthorizationService _authorizationService;

    public PrivacyController(IPrivacyArcoService privacyService, IAuthorizationService authorizationService)
    {
        _privacyService = privacyService;
        _authorizationService = authorizationService;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    [HttpGet("")]
    [HttpGet("Index")]
    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var vm = await _privacyService.GetPrivacyNoticePageAsync(CurrentUserId, cancellationToken);
        return View(vm);
    }

    [HttpGet("Terms")]
    [AllowAnonymous]
    public async Task<IActionResult> Terms(CancellationToken cancellationToken)
    {
        var vm = await _privacyService.GetTermsEulaPageAsync(CurrentUserId, cancellationToken);
        return View(vm);
    }

    [HttpGet("Credits")]
    [AllowAnonymous]
    public IActionResult Credits() => View();

    [HttpPost("AcceptNewVersion")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptNewVersion(
        bool aceptaAvisoPrivacidad,
        bool aceptaEula,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId)
        {
            return RedirectToAction("Login", "Security");
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var (ok, message) = await _privacyService.AcceptActivePrivacyVersionAsync(
            userId, ip, aceptaAvisoPrivacidad, aceptaEula, cancellationToken);

        TempData[ok ? "PrivacyNotice" : "PrivacyError"] = message;

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Arco")]
    [Authorize]
    public async Task<IActionResult> Arco(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId)
        {
            return RedirectToAction("Login", "Security");
        }

        var vm = await _privacyService.GetUserArcoPortalAsync(userId, cancellationToken);
        return View(vm);
    }

    [HttpPost("SubmitArco")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitArco(SubmitArcoInputModel input, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId)
        {
            return RedirectToAction("Login", "Security");
        }

        if (!ModelState.IsValid)
        {
            var portal = await _privacyService.GetUserArcoPortalAsync(userId, cancellationToken);
            portal.NewRequest = input;
            return View(nameof(Arco), portal);
        }

        var res = await _privacyService.SubmitArcoRequestAsync(userId, input, cancellationToken);
        TempData[res.Succeeded ? "PrivacyNotice" : "PrivacyError"] = res.Message;
        return RedirectToAction(nameof(Arco));
    }

    [HttpPost("ExportPortability")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportPortability(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId)
        {
            return RedirectToAction("Login", "Security");
        }

        var result = await _privacyService.GeneratePortabilityExportsAsync(userId, "PORTABILIDAD_PRE_CANCELACION", cancellationToken);
        TempData[result.Succeeded ? "PrivacyNotice" : "PrivacyError"] = result.Message;
        return RedirectToAction(nameof(Arco));
    }

    [HttpGet("DownloadExport/{id:long}")]
    [Authorize]
    public async Task<IActionResult> DownloadExport(long id, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId)
        {
            return RedirectToAction("Login", "Security");
        }

        var canResolveAll = (await _authorizationService.AuthorizeAsync(User, "Permiso:ARCO_RESOLVER")).Succeeded;

        var file = await _privacyService.GetExportDownloadAsync(userId, canResolveAll, id, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        Response.Headers["X-Content-SHA256"] = file.Sha256Hex;
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("UpdateOpposition")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOpposition(OppositionPreferencesInputModel input, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId)
        {
            return RedirectToAction("Login", "Security");
        }

        var res = await _privacyService.ExerciseDirectOppositionAsync(userId, input, cancellationToken);
        TempData[res.Succeeded ? "PrivacyNotice" : "PrivacyError"] = res.Message;
        return RedirectToAction(nameof(Arco));
    }

    [HttpGet("Officer")]
    [Permiso("ARCO_RESOLVER")]
    public async Task<IActionResult> Officer(CancellationToken cancellationToken)
    {
        var vm = await _privacyService.GetOfficerDashboardAsync(cancellationToken);
        return View(vm);
    }

    [HttpPost("ResolveArco")]
    [Permiso("ARCO_RESOLVER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveArco(ResolveArcoInputModel input, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long officerId)
        {
            return RedirectToAction("Login", "Security");
        }

        var (ok, message) = await _privacyService.ResolveArcoRequestAsync(officerId, input, cancellationToken);
        TempData[ok ? "PrivacyNotice" : "PrivacyError"] = message;
        return RedirectToAction(nameof(Officer));
    }

    [HttpPost("PublishVersion")]
    [Permiso("ARCO_RESOLVER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PublishVersion(PublishPrivacyVersionModel input, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long actorId)
        {
            return RedirectToAction("Login", "Security");
        }

        if (!ModelState.IsValid)
        {
            var vm = await _privacyService.GetOfficerDashboardAsync(cancellationToken);
            vm.NewVersion = input;
            return View(nameof(Officer), vm);
        }

        var (ok, message) = await _privacyService.PublishNewPrivacyVersionAsync(actorId, input, cancellationToken);
        TempData[ok ? "PrivacyNotice" : "PrivacyError"] = message;
        return RedirectToAction(nameof(Officer));
    }
}
