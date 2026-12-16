using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = "Veteriner")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class VeterinerController(ApplicationDbContext db, UserManager<IdentityUser> users) : Controller
{
    private IQueryable<Veterinarian> MyProfile =>
        db.Veterinarians.Where(v => v.UserId == users.GetUserId(User) && v.IsActive);

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var vet = await MyProfile.AsNoTracking().SingleOrDefaultAsync();
        if (vet == null) return View(new VeterinerDashboard(false, [], [], []));

        var now = DateTime.Now;
        var appointments = db.Appointments.AsNoTracking()
            .Include(a => a.Pet).Include(a => a.Service)
            .Where(a => a.VeterinarianId == vet.Id);
        var pending = await appointments
            .Where(a => a.Status == AppointmentStatus.Pending && a.StartTime > now)
            .OrderBy(a => a.StartTime).ToListAsync();
        var approved = await appointments
            .Where(a => a.Status == AppointmentStatus.Approved && a.EndTime > now)
            .OrderBy(a => a.StartTime).ToListAsync();
        var hours = await db.VeterinarianAvailabilities.AsNoTracking()
            .Where(w => w.VeterinarianId == vet.Id)
            .OrderBy(w => ((int)w.Day + 6) % 7).ThenBy(w => w.StartTime).ToListAsync();
        return View(new VeterinerDashboard(true, pending, approved, hours));
    }

    [HttpPost]
    public Task<IActionResult> Approve([FromRoute] int id) =>
        Decide(id, AppointmentStatus.Approved, null);

    [HttpPost]
    public Task<IActionResult> Reject([FromRoute] int id, [FromForm] string? reason) =>
        Decide(id, AppointmentStatus.Rejected, reason?.Trim());

    private async Task<IActionResult> Decide(int id, AppointmentStatus decision, string? reason)
    {
        // Kontrol ve karar aynı SQLite yazma işlemi içinde gerçekleşir.
        await using var tx = await db.Database.BeginTransactionAsync();
        var owned = db.Appointments.Where(a => a.Id == id && MyProfile.Any(v => v.Id == a.VeterinarianId));
        var appointment = await owned.SingleOrDefaultAsync();
        if (appointment == null) return NotFound();
        if (decision == AppointmentStatus.Rejected && (string.IsNullOrWhiteSpace(reason) || reason.Length > 500))
            return Notice("Ret nedeni 1–500 karakter olmalı.", false);

        var now = DateTime.Now;
        var pending = owned.Where(a => a.Status == AppointmentStatus.Pending && a.StartTime > now);
        if (decision == AppointmentStatus.Approved)
        {
            var day = appointment.StartTime.DayOfWeek;
            var start = TimeOnly.FromDateTime(appointment.StartTime);
            var end = TimeOnly.FromDateTime(appointment.EndTime);
            // Talep alındıktan sonra klinik, hizmet veya hekim saatleri değişmiş olabilir.
            pending = pending.Where(a =>
                a.Service!.IsActive && a.Service.ClinicId == a.Veterinarian!.ClinicId &&
                db.VeterinarianServices.Any(s => s.VeterinarianId == a.VeterinarianId && s.ServiceId == a.ServiceId) &&
                db.ClinicWorkingHours.Any(h => h.ClinicId == a.Service.ClinicId && h.Day == day &&
                    !h.IsClosed && h.OpeningTime <= start && h.ClosingTime >= end) &&
                db.VeterinarianAvailabilities.Any(w => w.VeterinarianId == a.VeterinarianId &&
                    w.Day == day && w.StartTime <= start && w.EndTime >= end) &&
                !db.Appointments.Any(other => other.Id != a.Id && other.VeterinarianId == a.VeterinarianId &&
                    (other.Status == AppointmentStatus.Approved || other.Status == AppointmentStatus.Pending) &&
                    other.StartTime < a.EndTime && a.StartTime < other.EndTime));
        }

        if (!await pending.AnyAsync())
            return Notice("Talep artık beklemiyor, zamanı geçti veya çalışma koşulları değişti.", false);

        appointment.Status = decision;
        appointment.RejectionReason = reason;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Notice(decision == AppointmentStatus.Approved ? "Randevu onaylandı." : "Randevu reddedildi.", true);
    }

    private IActionResult Notice(string message, bool success)
    {
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Dashboard));
    }
}
