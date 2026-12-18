using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetCare.Services;

namespace VetCare.Controllers;

[Authorize(Roles = "Üye")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class UyeController(UserManager<IdentityUser> users, VaccinationService vaccines) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        var ownerId = users.GetUserId(User);
        if (ownerId == null) return Forbid();
        return View(await vaccines.SummaryAsync(ownerId));
    }
}
