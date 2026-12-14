using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetCare.Models;

namespace VetCare.Controllers;

public class HomeController : Controller
{
    [Microsoft.AspNetCore.Authorization.Authorize]
    public IActionResult Panel()
    {
        var controller = PanelRoutes.ControllerFor(User);
        return controller == null ? RedirectToAction(nameof(Index)) : RedirectToAction("Dashboard", controller);
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
