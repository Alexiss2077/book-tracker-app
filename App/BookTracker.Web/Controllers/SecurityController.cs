using System.Security.Claims;
using BookTracker.Web.Models.Security;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BookTracker.Web.Controllers;

[Route("Security")]
public sealed class SecurityController : Controller
{
    private const string Pending2faCookieName = "BookTracker.Pending2fa";
    private readonly ISecurityService _securityService;
    private readonly IDataProtector _pending2faProtector;

    public SecurityController(ISecurityService securityService, IDataProtectionProvider dataProtectionProvider)
    {
        _securityService = securityService;
        _pending2faProtector = dataProtectionProvider.CreateProtector("BookTracker.Pending2fa.v1");
    }

    [HttpGet("Register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(CancellationToken cancellationToken)
    {
        var (version, content) = await _securityService.GetActivePrivacyNoticeAsync(cancellationToken);
        return View(new RegisterViewModel
        {
            VersionAvisoVigente = version,
            ContenidoAvisoVigente = content
        });
    }

    [HttpPost("Register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        var (version, content) = await _securityService.GetActivePrivacyNoticeAsync(cancellationToken);
        model.VersionAvisoVigente = version;
        model.ContenidoAvisoVigente = content;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var result = await _securityService.RegisterAsync(model, ip, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SecurityNotice"] = result.Message;
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("Login")]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("Login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login-ip")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var ua = Request.Headers.UserAgent.ToString();

        var result = await _securityService.AuthenticatePasswordAsync(
            model.CorreoOUsuario, model.Contrasena, ip, ua, cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? SecurityService.GenericLoginError);
            return View(model);
        }

        if (result.RequiresTwoFactor && result.UserId.HasValue)
        {
            var payload = $"{result.UserId.Value}|{DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds()}";
            var protectedPayload = _pending2faProtector.Protect(payload);

            Response.Cookies.Append(Pending2faCookieName, protectedPayload, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = true,
                Expires = DateTimeOffset.UtcNow.AddMinutes(5)
            });

            return RedirectToAction(nameof(Verify2fa), new { returnUrl = model.ReturnUrl });
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            result.Principal!,
            new AuthenticationProperties { IsPersistent = false });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet("Verify2fa")]
    [AllowAnonymous]
    public IActionResult Verify2fa(string? returnUrl = null)
    {
        return View(new Verify2faViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("Verify2fa")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login-ip")]
    public async Task<IActionResult> Verify2fa(Verify2faViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!TryReadPending2faUserId(out var userId))
        {
            return RedirectToAction(nameof(Login));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var ua = Request.Headers.UserAgent.ToString();

        var result = await _securityService.CompleteTwoFactorAsync(userId, model.Codigo, ip, ua, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Código 2FA inválido.");
            return View(model);
        }

        Response.Cookies.Delete(Pending2faCookieName);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            result.Principal!,
            new AuthenticationProperties { IsPersistent = false });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet("TwoFactor")]
    [Authorize]
    public async Task<IActionResult> TwoFactor(CancellationToken cancellationToken)
    {
        if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return RedirectToAction(nameof(Login));
        }

        var vm = await _securityService.BeginTwoFactorEnrollmentAsync(userId, cancellationToken);
        return View(vm);
    }

    [HttpPost("TwoFactor")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TwoFactor(Enable2faViewModel model, CancellationToken cancellationToken)
    {
        if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return RedirectToAction(nameof(Login));
        }

        var (ok, message, backupCodes) = await _securityService.ConfirmTwoFactorEnrollmentAsync(
            userId, model.SecretBase32, model.CodigoVerificacion, cancellationToken);

        if (!ok)
        {
            ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        TempData["SecurityNotice"] = message;
        return View(new Enable2faViewModel
        {
            IsEnabled = true,
            BackupCodes = backupCodes
        });
    }

    [HttpGet("ForgotPassword")]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost("ForgotPassword")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login-ip")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _securityService.RequestPasswordRecoveryAsync(model.Correo, cancellationToken);
        TempData["SecurityNotice"] = result.Message;
        return RedirectToAction(nameof(ForgotPassword));
    }

    [HttpGet("ResetPassword")]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? token = null)
    {
        return View(new ResetPasswordViewModel { Token = token ?? string.Empty });
    }

    [HttpPost("ResetPassword")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _securityService.ResetPasswordAsync(model.Token, model.NuevaContrasena, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SecurityNotice"] = result.Message;
        return RedirectToAction(nameof(Login));
    }

    [HttpPost("Logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            var sessionHash = User.FindFirstValue("bt:session_hash");
            await _securityService.LogoutAsync(userId, sessionHash, cancellationToken);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("AccessDenied")]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private bool TryReadPending2faUserId(out long userId)
    {
        userId = 0;
        if (!Request.Cookies.TryGetValue(Pending2faCookieName, out var protectedVal) || string.IsNullOrWhiteSpace(protectedVal))
        {
            return false;
        }

        try
        {
            var raw = _pending2faProtector.Unprotect(protectedVal);
            var parts = raw.Split('|');
            if (parts.Length != 2 ||
                !long.TryParse(parts[0], out userId) ||
                !long.TryParse(parts[1], out var expUnix))
            {
                return false;
            }

            return DateTimeOffset.UtcNow.ToUnixTimeSeconds() <= expUnix;
        }
        catch
        {
            return false;
        }
    }
}
