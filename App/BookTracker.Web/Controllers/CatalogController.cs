using System.Security.Claims;
using BookTracker.Web.Models.Catalog;
using BookTracker.Web.Security;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers;

[Route("Catalog")]
[Authorize]
public sealed class CatalogController : Controller
{
    private readonly ICatalogLibraryService _catalogService;
    private readonly IIsbnValidatorService _isbnValidator;

    public CatalogController(ICatalogLibraryService catalogService, IIsbnValidatorService isbnValidator)
    {
        _catalogService = catalogService;
        _isbnValidator = isbnValidator;
    }

    private long? CurrentUserId =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index([FromQuery] CatalogSearchViewModel filter, CancellationToken cancellationToken)
    {
        var vm = await _catalogService.SearchCatalogAsync(filter, cancellationToken);
        return View(vm);
    }

    [HttpGet("Details/{id:long}")]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        var vm = await _catalogService.GetBookDetailsAsync(id, cancellationToken);
        if (vm is null)
        {
            return NotFound();
        }
        return View(vm);
    }

    [HttpGet("RegisterBook")]
    [Permiso("CAT_CREAR_LIBRO")]
    public async Task<IActionResult> RegisterBook(CancellationToken cancellationToken)
    {
        var vm = await _catalogService.BuildRegisterBookModelAsync(null, cancellationToken);
        return View(vm);
    }

    [HttpPost("RegisterBook")]
    [Permiso("CAT_CREAR_LIBRO")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterBook(CatalogRegisterBookViewModel model, CancellationToken cancellationToken)
    {
        if (CurrentUserId is not long actorId)
        {
            return RedirectToAction("Login", "Security");
        }

        if (!ModelState.IsValid)
        {
            return View(await _catalogService.BuildRegisterBookModelAsync(model, cancellationToken));
        }

        var result = await _catalogService.RegisterBookWithEditionAsync(actorId, model, cancellationToken);
        if (!result.Succeeded)
        {
            Response.StatusCode = result.StatusCode;
            ModelState.AddModelError(nameof(model.Isbn13), result.Message);
            model.ConflictingBookId = result.ConflictingBookId;
            return View(await _catalogService.BuildRegisterBookModelAsync(model, cancellationToken));
        }

        TempData["CatalogNotice"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.IdLibro!.Value });
    }

    [HttpGet("ValidateIsbn")]
    public IActionResult ValidateIsbn(string isbn)
    {
        var res = _isbnValidator.Validate(isbn);
        return Json(new { valid = res.IsValid, normalized = res.NormalizedIsbn, format = res.Format, error = res.ErrorMessage });
    }
}
