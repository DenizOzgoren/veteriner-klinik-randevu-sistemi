using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetCare.Controllers;

[Authorize(Roles = "Üye")]
public class UyeController : Controller
{
    public IActionResult Dashboard() => View();
}
