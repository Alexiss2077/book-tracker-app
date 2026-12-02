using System.Security.Claims;
using BookTracker.Web.Models.Community;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Authorize]
public sealed class ClubsController : Controller
{
    private readonly IClubCommunityService _clubService;
    private readonly IAuthorizationService _authorizationService;

    public ClubsController(IClubCommunityService clubService, IAuthorizationService authorizationService)
    {
        _clubService = clubService;
        _authorizationService = authorizationService;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    private async Task<bool> CanModerateAllAsync() =>
        (await _authorizationService.AuthorizeAsync(User, "Permiso:CLU_MODERAR_FORO")).Succeeded;

    [HttpGet("Clubs")]
    [HttpGet("Clubs/Index")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var vm = await _clubService.GetDashboardAsync(userId, cancellationToken);
        return View(vm);
    }

    [HttpPost("Clubs/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string nombreClub, string privacidad, int limiteMiembros, string? descripcion, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.CreateClubAsync(userId, nombreClub, privacidad, limiteMiembros, descripcion, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/Join")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(long idClubLectura, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.JoinClubAsync(userId, idClubLectura, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/Leave")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave(long idClubLectura, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.LeaveClubAsync(userId, idClubLectura, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/AssignBook")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignBook(long idClubLectura, long idLibro, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.AssignClubBookAsync(userId, idClubLectura, idLibro, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/ScheduleMeeting")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ScheduleMeeting(ScheduleMeetingRequest request, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (!ModelState.IsValid)
        {
            TempData["ClubError"] = "Completa título y fecha válida para la reunión.";
            return RedirectToAction(nameof(Index));
        }

        var res = await _clubService.ScheduleMeetingAsync(userId, request, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Endpoint JSON S05 para programación de reunión de club con validación de rol y notificaciones.
    /// </summary>
    [HttpPost("api/clubs/meetings")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> ScheduleMeetingApi([FromBody] ScheduleMeetingRequest request, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return Unauthorized();
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var res = await _clubService.ScheduleMeetingAsync(userId, request, cancellationToken);
        if (!res.Succeeded)
        {
            return StatusCode(res.StatusCode, new { error = res.Message });
        }

        return StatusCode(StatusCodes.Status201Created, new
        {
            reunion_id = res.IdReunionClub,
            total_invitados = res.TotalInvitados,
            message = res.Message
        });
    }

    [HttpPost("Clubs/ConfirmAttendance")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmAttendance(long idReunionClub, string estadoAsistencia, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.ConfirmAttendanceAsync(userId, idReunionClub, estadoAsistencia, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/PostMessage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PostMessage(long idClubLectura, string contenido, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.PostClubMessageAsync(userId, idClubLectura, contenido, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/ModerateMessage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ModerateMessage(long idMensajeClub, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.ModerateClubMessageAsync(userId, await CanModerateAllAsync(), idMensajeClub, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/Follow")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Follow(long idUsuarioSeguido, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.FollowUserAsync(userId, idUsuarioSeguido, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/CreateChallenge")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateChallenge(string nombreReto, int metaLibros, DateOnly fechaInicio, DateOnly fechaFin, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.CreateChallengeAsync(userId, nombreReto, metaLibros, fechaInicio, fechaFin, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/UpdateChallenge")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateChallenge(long idRetoLectura, int? nuevoAvance, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.JoinOrUpdateChallengeAsync(userId, idRetoLectura, nuevoAvance, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/RecommendBook")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecommendBook(long idUsuarioReceptor, long idLibro, string? mensaje, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.RecommendBookAsync(userId, idUsuarioReceptor, idLibro, mensaje, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Clubs/MarkRecommendationSeen")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRecommendationSeen(long idRecomendacionLibro, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _clubService.MarkRecommendationSeenAsync(userId, idRecomendacionLibro, cancellationToken);
        TempData[res.Succeeded ? "ClubNotice" : "ClubError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}
