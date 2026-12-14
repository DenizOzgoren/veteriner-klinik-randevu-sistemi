using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;

namespace VetCare.Controllers;

public class ServicesController(ApplicationDbContext db) : ManagementController(db)
{
    public async Task<IActionResult> Index(string? q, int? clinicId, bool? active)
    {
        await ClinicsAsync(clinicId);
        var query = Db.Services.Include(s => s.Clinic).AsQueryable();
        if (clinicId.HasValue) query = query.Where(s => s.ClinicId == clinicId);
        if (active.HasValue) query = query.Where(s => s.IsActive == active);
        var services = await query.OrderBy(s => s.Name).ToListAsync();
        return View(services.Where(s => Matches(q, s.Name)).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id = 0)
    {
        var service = id == 0 ? new Service { DurationMinutes = 30 } : await Db.Services.FindAsync(id);
        if (service == null) return NotFound();
        await ClinicsAsync(service.ClinicId);
        return View(service);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int id,
        [Bind("ClinicId,Name,Description,DurationMinutes,IsActive")] Service input, string? price)
    {
        await using var tx = await Db.Database.BeginTransactionAsync();
        var service = id == 0 ? new Service() : await Db.Services.FindAsync(id);
        if (service == null) return NotFound();
        if (!decimal.TryParse(price?.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var amount) || amount > 1000000 || decimal.Round(amount, 2) != amount)
            Error("Ücret 0 ile 1.000.000 TL arasında ve en fazla iki ondalık basamaklı olmalı.");
        if (!await Db.Clinics.AnyAsync(c => c.Id == input.ClinicId)) Error("Geçerli bir klinik seçin.");
        if (id != 0 && input.ClinicId != service.ClinicId && await IsLinked(id))
            Error("Hekim veya randevu bağlantısı olan hizmetin kliniği değiştirilemez.");
        if (!ModelState.IsValid)
        {
            await ClinicsAsync(input.ClinicId);
            return View(service);
        }

        service.Name = input.Name.Trim();
        service.ClinicId = input.ClinicId;
        service.Description = input.Description?.Trim();
        service.DurationMinutes = input.DurationMinutes;
        service.Price = amount;
        service.IsActive = input.IsActive;
        if (id == 0) Db.Add(service);
        await Db.SaveChangesAsync();
        await tx.CommitAsync();
        return Notice("Hizmet kaydedildi.");
    }

    private async Task<bool> IsLinked(int id) =>
        await Db.Appointments.AnyAsync(a => a.ServiceId == id) ||
        await Db.VeterinarianServices.AnyAsync(s => s.ServiceId == id);

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        await using var tx = await Db.Database.BeginTransactionAsync();
        var service = await Db.Services.FindAsync(id);
        if (service == null) return NotFound();
        if (await IsLinked(id))
            return Notice("Hekim veya randevu bağlantısı olan hizmet silinemez. Pasif yapabilirsiniz.", error: true);
        Db.Remove(service);
        await Db.SaveChangesAsync();
        await tx.CommitAsync();
        return Notice("Hizmet silindi.");
    }
}
