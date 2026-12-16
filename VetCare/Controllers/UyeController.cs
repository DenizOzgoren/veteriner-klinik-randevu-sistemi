using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;

namespace VetCare.Controllers;

[Authorize(Roles = "Üye")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class UyeController(ApplicationDbContext db, UserManager<IdentityUser> users) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        var ownerId = users.GetUserId(User);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var dates = await db.Vaccinations.Where(v => v.Pet!.OwnerId == ownerId)
            .Select(v => v.NextDoseDate).ToListAsync();
        return View(dates.CountBy(date => Vaccination.GetDoseStatus(date, today)).ToDictionary());
    }
}
