using System.Security.Claims;
using BookTracker.Web.Models.Catalog;
using BookTracker.Web.Security;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Route("Library")]
[Authorize]
public sealed class LibraryController : Controller
{
    private readonly ICatalogLibraryService _libraryService;

    public LibraryController(ICatalogLibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index([FromQuery] LibraryDashboardViewModel filter, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var vm = await _libraryService.GetLibraryDashboardAsync(userId, filter, cancellationToken);
        return View(vm);
    }

    [HttpPost("QuickAdd")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickAdd(long idEdicion, long? idEstadoLectura, bool esFavorito, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.QuickAddEditionAsync(userId, idEdicion, idEstadoLectura, esFavorito, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("UpdateStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(long idEjemplar, long idEstadoLectura, bool? esFavorito, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.UpdateEjemplarStatusAsync(userId, idEjemplar, idEstadoLectura, esFavorito, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("CreateEstante")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEstante(string nombreEstante, bool esPublico, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.CreateEstanteAsync(userId, nombreEstante, esPublico, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("AssignEstante")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignEstante(long idEjemplar, long idEstante, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.AssignEjemplarToEstanteAsync(userId, idEjemplar, idEstante, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("CreateColeccion")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateColeccion(string nombreColeccion, bool esPublica, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.CreateColeccionAsync(userId, nombreColeccion, esPublica, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("AssignColeccion")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignColeccion(long idEjemplar, long idColeccion, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.AssignEjemplarToColeccionAsync(userId, idEjemplar, idColeccion, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("CreateEtiqueta")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEtiqueta(string nombreEtiqueta, string colorHex, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.CreateEtiquetaAsync(userId, nombreEtiqueta, colorHex, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("AssignEtiqueta")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignEtiqueta(long idEjemplar, long idEtiqueta, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.AssignEtiquetaToEjemplarAsync(userId, idEjemplar, idEtiqueta, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Acquire/{idEdicion:long?}")]
    public async Task<IActionResult> Acquire(long? idEdicion, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var vm = await _libraryService.BuildAcquireModelAsync(userId, idEdicion, null, cancellationToken);
        return View(vm);
    }

    // El formulario se abre en Acquire/{idEdicion} y su action conserva ese id; se acepta en ambas rutas.
    // La edición que se registra es la del campo IdEdicion del formulario.
    [HttpPost("Acquire/{idEdicion:long?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Acquire(AcquireEditionViewModel model, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (!ModelState.IsValid)
        {
            return View(await _libraryService.BuildAcquireModelAsync(userId, model.IdEdicion, model, cancellationToken));
        }

        var res = await _libraryService.RegisterAcquisitionAsync(userId, model, cancellationToken);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.Message);
            return View(await _libraryService.BuildAcquireModelAsync(userId, model.IdEdicion, model, cancellationToken));
        }

        TempData["LibraryNotice"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("DownloadDigital/{id:long}")]
    public async Task<IActionResult> DownloadDigital(long id, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var file = await _libraryService.DownloadDigitalFileAsync(userId, id, cancellationToken);
        if (file is null) return NotFound();

        Response.Headers["X-Content-SHA256"] = file.Sha256Hex;
        Response.Headers["X-Integrity-Verified"] = file.IntegrityVerified ? "true" : "false";
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("AddWishlist")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddWishlist(long idLibro, int prioridad, string? notaDeseo, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.AddWishlistItemAsync(userId, idLibro, prioridad, notaDeseo, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("RemoveWishlist")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveWishlist(long idWishlistItem, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.RemoveWishlistItemAsync(userId, idWishlistItem, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Import")]
    [Permiso("BIB_IMPORTAR_CSV")]
    public async Task<IActionResult> Import(CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var vm = await _libraryService.GetImportPageAsync(userId, cancellationToken);
        return View(vm);
    }

    [HttpPost("Import")]
    [Permiso("BIB_IMPORTAR_CSV")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(ImportPageViewModel model, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        if (model.ArchivoCsv is null || model.ArchivoCsv.Length == 0)
        {
            ModelState.AddModelError(nameof(model.ArchivoCsv), "Selecciona un archivo CSV válido.");
            var vm = await _libraryService.GetImportPageAsync(userId, cancellationToken);
            vm.OrigenPlataforma = model.OrigenPlataforma;
            return View(vm);
        }

        await using var stream = model.ArchivoCsv.OpenReadStream();
        var res = await _libraryService.ImportLibraryCsvAsync(userId, model.OrigenPlataforma, model.ArchivoCsv.FileName, stream, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Import));
    }

    [HttpPost("RetryImportRow")]
    [Permiso("BIB_IMPORTAR_CSV")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RetryImportRow(long idDetalleImportacion, string correctedIsbn13, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long userId) return RedirectToAction("Login", "Security");
        var res = await _libraryService.RetryImportRowAsync(userId, idDetalleImportacion, correctedIsbn13, cancellationToken);
        TempData[res.Succeeded ? "LibraryNotice" : "LibraryError"] = res.Message;
        return RedirectToAction(nameof(Import));
    }
}
