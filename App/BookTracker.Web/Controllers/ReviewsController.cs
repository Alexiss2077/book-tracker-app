using System.Security.Claims;
using BookTracker.Web.Models.Reading;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Route("Reviews")]
[Authorize]
public sealed class ReviewsController : Controller
{
    private readonly IReviewService _reviewService;
    private readonly IAuthorizationService _authorizationService;

    public ReviewsController(IReviewService reviewService, IAuthorizationService authorizationService)
    {
        _reviewService = reviewService;
        _authorizationService = authorizationService;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    private async Task<bool> CanModerateAllAsync() =>
        (await _authorizationService.AuthorizeAsync(User, "Permiso:CLU_MODERAR_FORO")).Succeeded ||
        (await _authorizationService.AuthorizeAsync(User, "Permiso:AUD_CONSULTAR_BITACORA")).Succeeded;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(long? idLibro, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var vm = await _reviewService.GetPortalAsync(userId, idLibro, cancellationToken);
        return View(vm);
    }

    [HttpPost("Submit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(SubmitReviewViewModel newReview, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (!ModelState.IsValid)
        {
            var portal = await _reviewService.GetPortalAsync(userId, null, cancellationToken);
            portal.NewReview = newReview;
            return View("Index", portal);
        }

        var res = await _reviewService.SubmitReviewAndRatingAsync(userId, newReview, cancellationToken);
        TempData[res.Succeeded ? "ReviewNotice" : "ReviewError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("React")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> React(long idResena, string tipoReaccion, long? idLibro, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _reviewService.ReactAsync(userId, idResena, tipoReaccion, cancellationToken);
        TempData[res.Succeeded ? "ReviewNotice" : "ReviewError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idLibro });
    }

    [HttpPost("Comment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Comment(long idResena, string contenido, long? idLibro, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _reviewService.AddCommentAsync(userId, idResena, contenido, cancellationToken);
        TempData[res.Succeeded ? "ReviewNotice" : "ReviewError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idLibro });
    }

    [HttpPost("DeactivateReview")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateReview(long idResena, long? idLibro, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _reviewService.DeactivateReviewAsync(userId, await CanModerateAllAsync(), idResena, cancellationToken);
        TempData[res.Succeeded ? "ReviewNotice" : "ReviewError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idLibro });
    }

    [HttpPost("DeactivateComment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateComment(long idResenaComentario, long? idLibro, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _reviewService.DeactivateCommentAsync(userId, await CanModerateAllAsync(), idResenaComentario, cancellationToken);
        TempData[res.Succeeded ? "ReviewNotice" : "ReviewError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idLibro });
    }
}
