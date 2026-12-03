using System.Security.Claims;
using BookTracker.Web.Models.Reading;
using BookTracker.Web.Security;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Authorize]
public sealed class ReadingController : Controller
{
    private readonly IReadingTrackingService _readingService;

    public ReadingController(IReadingTrackingService readingService)
    {
        _readingService = readingService;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    [HttpGet("Reading")]
    [HttpGet("Reading/Index")]
    public async Task<IActionResult> Index(long? idEjemplar, string? q, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var vm = await _readingService.GetDashboardAsync(userId, idEjemplar, q, cancellationToken);
        return View(vm);
    }

    [HttpPost("Reading/CreateLugar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLugar(string nombreLugar, string tipoAmbiente, long? idEjemplar, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _readingService.CreateLugarLecturaAsync(userId, nombreLugar, tipoAmbiente, cancellationToken);
        // Desde el formulario de sesión se pide JSON para agregar el lugar sin recargar la página
        if (Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase))
        {
            var ambiente = string.IsNullOrWhiteSpace(tipoAmbiente) ? "INTERIOR" : tipoAmbiente.Trim().ToUpperInvariant();
            return Json(new { ok = res.Succeeded, message = res.Message, id = res.EntityId, text = res.Succeeded ? $"{nombreLugar.Trim()} ({ambiente})" : null });
        }
        TempData[res.Succeeded ? "ReadingNotice" : "ReadingError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idEjemplar });
    }

    [HttpPost("Reading/StartCycle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartCycle(long idEjemplarUsuario, bool esRelectura, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _readingService.StartCycleAsync(userId, idEjemplarUsuario, esRelectura, cancellationToken);
        TempData[res.Succeeded ? "ReadingNotice" : "ReadingError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idEjemplar = idEjemplarUsuario });
    }

    [HttpPost("Reading/CompleteSession")]
    [Permiso("LEC_REGISTRAR_SESION")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteSession(CompleteReadingSessionViewModel model, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (!ModelState.IsValid)
        {
            TempData["ReadingError"] = "Verifica los datos de páginas y horario de la sesión.";
            return RedirectToAction(nameof(Index), new { idEjemplar = model.IdEjemplarUsuario });
        }

        var res = await _readingService.CompleteSessionAsync(userId, model, cancellationToken);
        TempData[res.Succeeded ? "ReadingNotice" : "ReadingError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idEjemplar = model.IdEjemplarUsuario });
    }

    /// <summary>
    /// Endpoint JSON S04 para finalización de sesión cronometrada con pausas y métricas PPM.
    /// </summary>
    [HttpPost("api/reading/sessions/complete")]
    [Permiso("LEC_REGISTRAR_SESION")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CompleteSessionApi([FromBody] CompleteReadingSessionViewModel model, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return Unauthorized();
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var res = await _readingService.CompleteSessionAsync(userId, model, cancellationToken);
        if (!res.Succeeded)
        {
            return StatusCode(res.StatusCode, new { error = res.Message });
        }

        return StatusCode(StatusCodes.Status201Created, new
        {
            sesion_id = res.IdSesionLectura,
            net_minutes = res.MinutosNetos,
            pages_per_minute = res.PaginasPorMinuto,
            progress_percentage = res.PorcentajeAvance,
            new_streak = res.RachaActualDias,
            book_completed = res.LibroCompletado,
            achievement_unlocked = res.LogroDesbloqueado,
            message = res.Message
        });
    }

    [HttpPost("Reading/CreateNote")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateNote(CreateNoteViewModel model, long? idEjemplar, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (!ModelState.IsValid)
        {
            TempData["ReadingError"] = "Completa título y contenido válidos para guardar la nota.";
            return RedirectToAction(nameof(Index), new { idEjemplar });
        }

        var res = await _readingService.CreateNoteAsync(userId, model, cancellationToken);
        TempData[res.Succeeded ? "ReadingNotice" : "ReadingError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idEjemplar });
    }

    [HttpPost("Reading/ToggleNotePrivacy")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleNotePrivacy(long idNota, long? idEjemplar, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _readingService.ToggleNotePrivacyAsync(userId, idNota, cancellationToken);
        TempData[res.Succeeded ? "ReadingNotice" : "ReadingError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idEjemplar });
    }

    [HttpGet("Reading/NoteAttachment/{id:long}")]
    public async Task<IActionResult> NoteAttachment(long id, long? idEjemplar, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var file = await _readingService.GetNoteAttachmentAsync(userId, id, cancellationToken);
        if (file is null)
        {
            TempData["ReadingError"] = "La imagen adjunta de esa nota no está disponible.";
            return RedirectToAction(nameof(Index), new { idEjemplar });
        }

        // Solo se aceptan PNG/JPG (tipo MIME fijado por el servidor y nosniff global): se muestra en el navegador en lugar de descargarse
        Response.Headers.ContentDisposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline")
        {
            FileNameStar = file.Value.FileName
        }.ToString();
        return File(file.Value.Bytes, file.Value.ContentType);
    }

    [HttpPost("Reading/CreateCita")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCita(CreateCitaViewModel model, long? idEjemplar, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (!ModelState.IsValid)
        {
            TempData["ReadingError"] = "El texto de la cita es obligatorio.";
            return RedirectToAction(nameof(Index), new { idEjemplar });
        }

        var res = await _readingService.CreateCitaAsync(userId, model, cancellationToken);
        TempData[res.Succeeded ? "ReadingNotice" : "ReadingError"] = res.Message;
        return RedirectToAction(nameof(Index), new { idEjemplar });
    }
}
