using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetCare.Controllers;

[Authorize(Roles = "Veteriner")]
public class VeterinerController : Controller
{
    public IActionResult Dashboard() => View();
}
