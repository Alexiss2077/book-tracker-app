using BookTracker.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookTracker.Web.Controllers.Admin;

[Route("Admin")]
[Authorize]
public sealed class AdminController : Controller
{
    private readonly IAuthorizationService _auth;

    public AdminController(IAuthorizationService auth) => _auth = auth;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        // AdminAreaAuthorizationFilter ya exige un permiso de personal; aquí solo se muestran las entidades que el usuario puede abrir
        var granted = await AdminAreaAccess.GetGrantedPermissionsAsync(_auth, User, HttpContext);
        ViewData["CanHotSwap"] = granted.Contains("SEC_GESTION_USUARIOS");
        return View("~/Views/Admin/Index.cshtml", AdminAreaAccess.VisibleSubmodules(granted));
    }
}
