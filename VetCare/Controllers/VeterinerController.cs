using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;
using VetCare.Services;

namespace VetCare.Controllers;

[Authorize(Roles = "Veteriner")]
public class VeterinerController(ApplicationDbContext db, UserManager<IdentityUser> users,
    AppointmentService bookings) : AppointmentReviewController(bookings)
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
            .Where(a => a.Status == AppointmentStatus.Approved)
            .OrderBy(a => a.StartTime).ToListAsync();
        var hours = await db.VeterinarianAvailabilities.AsNoTracking()
            .Where(w => w.VeterinarianId == vet.Id)
            .OrderBy(w => ((int)w.Day + 6) % 7).ThenBy(w => w.StartTime).ToListAsync();
        return View(new VeterinerDashboard(true, pending, approved, hours));
    }

    private IQueryable<Appointment> Assigned => db.Appointments
        .Where(a => MyProfile.Any(v => v.Id == a.VeterinarianId));

    [HttpGet]
    public async Task<IActionResult> Complete([FromRoute] int id)
    {
        var visit = await Assigned.AsNoTracking().Include(a => a.Pet).Include(a => a.Service)
            .SingleOrDefaultAsync(a => a.Id == id);
        if (visit == null) return NotFound();
        if (visit.Status != AppointmentStatus.Approved || visit.EndTime > DateTime.Now)
            return Conflict("Yalnızca süresi dolmuş onaylı randevular tamamlanabilir.");
        return View(new ExaminationNote { AppointmentId = id, Appointment = visit });
    }

    [HttpPost]
    public async Task<IActionResult> Complete([FromRoute] int id,
        [FromForm, Bind("Findings,Diagnosis,Treatment,FollowUpDate")] ExaminationNote note)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var visit = await Assigned.Include(a => a.Pet).Include(a => a.Service)
            .SingleOrDefaultAsync(a => a.Id == id);
        if (visit == null) return NotFound();
        if (visit.Status != AppointmentStatus.Approved || visit.EndTime > DateTime.Now ||
            await db.ExaminationNotes.AnyAsync(n => n.AppointmentId == id))
            return Conflict("Randevu henüz bitmemiş veya daha önce tamamlanmış.");

        // Randevu numarası yalnızca doğrulanmış rota kaydından alınır.
        note.AppointmentId = visit.Id;
        ModelState.Remove(nameof(ExaminationNote.AppointmentId));
        if (note.FollowUpDate <= DateOnly.FromDateTime(visit.StartTime))
            ModelState.AddModelError(nameof(note.FollowUpDate), "Kontrol tarihi muayeneden sonra olmalı.");
        note.Appointment = visit;
        if (!ModelState.IsValid) return View(note);

        note.Findings = note.Findings.Trim();
        note.Diagnosis = note.Diagnosis?.Trim();
        note.Treatment = note.Treatment?.Trim();
        db.ExaminationNotes.Add(note);
        visit.Status = AppointmentStatus.Completed;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Success"] = "Muayene kaydedildi ve randevu tamamlandı.";
        return RedirectToAction(nameof(Dashboard));
    }
}
