using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers.Admin;

[Route("Admin")]
[Authorize]
public sealed class AdminController : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        return View("~/Views/Admin/Index.cshtml", AdminCatalogRegistry.Submodules);
    }
}
