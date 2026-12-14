using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;

namespace VetCare.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        ViewData["Clinics"] = await db.Clinics.CountAsync();
        ViewData["Vets"] = await db.Veterinarians.CountAsync();
        ViewData["Services"] = await db.Services.CountAsync();
        return View();
    }
}
