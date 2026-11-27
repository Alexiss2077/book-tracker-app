using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using BookTracker.Web.Models;

namespace BookTracker.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy() => RedirectToAction("Index", "Privacy");

    public IActionResult Credits() => RedirectToAction("Credits", "Privacy");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
