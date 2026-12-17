using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;
using VetCare.Services;

namespace VetCare.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext db, AppointmentService bookings) : AppointmentReviewController(bookings)
{
    public async Task<IActionResult> Dashboard()
    {
        ViewData["Clinics"] = await db.Clinics.CountAsync();
        ViewData["Vets"] = await db.Veterinarians.CountAsync();
        ViewData["Services"] = await db.Services.CountAsync();
        var now = DateTime.Now;
        var pending = await db.Appointments.AsNoTracking()
            .Include(a => a.Veterinarian).Include(a => a.Pet).Include(a => a.Service)
            .Where(a => a.Status == AppointmentStatus.Pending && a.StartTime > now)
            .OrderBy(a => a.StartTime).ToListAsync();
        return View(pending);
    }
}
