using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;

namespace VetCare.Controllers;

public class ClinicsController(ApplicationDbContext db) : ManagementController(db)
{
    public async Task<IActionResult> Index(string? q, DayOfWeek? day)
    {
        var query = Db.Clinics.AsQueryable();
        if (day.HasValue)
            query = query.Where(c => Db.ClinicWorkingHours.Any(h => h.ClinicId == c.Id && h.Day == day && !h.IsClosed));
        var clinics = await query.OrderBy(c => c.Name).ToListAsync();
        return View(clinics.Where(c => Matches(q, c.Name, c.Address, c.Phone)).ToList());
    }

    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var clinic = await Db.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();
        ViewBag.Hours = await Db.ClinicWorkingHours.Where(h => h.ClinicId == id).ToListAsync();
        return View(clinic);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id = 0)
    {
        var clinic = id == 0 ? new Clinic() : await Db.Clinics.FindAsync(id);
        return clinic == null ? NotFound() : View(clinic);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Name,Address,Phone,Email,Description")] Clinic input)
    {
        var clinic = id == 0 ? new Clinic() : await Db.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();
        if (!ModelState.IsValid) return View(clinic);
        clinic.Name = input.Name.Trim();
        clinic.Phone = input.Phone.Trim();
        clinic.Address = input.Address.Trim();
        clinic.Description = input.Description?.Trim();
        clinic.Email = input.Email?.Trim();
        if (id == 0) Db.Add(clinic);
        await Db.SaveChangesAsync();
        return Notice("Klinik bilgileri kaydedildi.", clinic.Id);
    }

    [HttpPost]
    public async Task<IActionResult> Hours([FromRoute] int id, DayOfWeek? day, TimeOnly? start, TimeOnly? end, bool closed, int? hourId)
    {
        if (!ModelState.IsValid || day == null || !Enum.IsDefined(day.Value) ||
            (!closed && (start == null || end == null || start >= end)))
            return Notice("Geçerli bir gün seçin. Kapanış saati açılıştan sonra olmalı.", id, true);

        await using var tx = await Db.Database.BeginTransactionAsync();
        if (!await Db.Clinics.AnyAsync(c => c.Id == id)) return NotFound();
        var row = await Db.ClinicWorkingHours.SingleOrDefaultAsync(h => h.ClinicId == id && h.Day == day);
        if (row?.Id != hourId)
            return Notice("Gün zaten kayıtlı veya bilgiler değişti. Listeyi yenileyin.", id, true);

        var slots = await Db.VeterinarianAvailabilities
            .Where(a => a.Veterinarian!.ClinicId == id && a.Day == day).ToListAsync();
        if (slots.Any(a => closed || a.StartTime < start || a.EndTime > end))
            return Notice("Önce bu günün sınırları dışında kalan hekim müsaitliklerini değiştirin.", id, true);

        if (row == null)
        {
            row = new ClinicWorkingHour { ClinicId = id, Day = day.Value };
            Db.Add(row);
        }
        row.IsClosed = closed;
        row.OpeningTime = closed ? default : start!.Value;
        row.ClosingTime = closed ? default : end!.Value;
        await Db.SaveChangesAsync();
        await tx.CommitAsync();
        return Notice("Çalışma saatleri güncellendi.", id);
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        await using var tx = await Db.Database.BeginTransactionAsync();
        var clinic = await Db.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();
        if (await Db.Services.AnyAsync(s => s.ClinicId == id) || await Db.Veterinarians.AnyAsync(v => v.ClinicId == id))
            return Notice("Hizmet veya hekim kaydı olan klinik silinemez.", id, true);
        Db.Remove(clinic);
        await Db.SaveChangesAsync();
        await tx.CommitAsync();
        return Notice("Klinik ve çalışma saatleri silindi.");
    }
}
