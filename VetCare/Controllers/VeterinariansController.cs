using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

public class VeterinariansController(ApplicationDbContext db, UserManager<IdentityUser> users)
    : ManagementController(db)
{
    public async Task<IActionResult> Index(string? q, int? clinicId, bool? active)
    {
        await ClinicsAsync(clinicId);
        var query = Db.Veterinarians.Include(v => v.Clinic).AsQueryable();
        if (clinicId.HasValue) query = query.Where(v => v.ClinicId == clinicId);
        if (active.HasValue) query = query.Where(v => v.IsActive == active);
        var vets = await query.OrderBy(v => v.FullName).ToListAsync();
        return View(vets.Where(v => Matches(q, v.FullName, v.Specialties)).ToList());
    }

    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var vet = await Db.Veterinarians.Include(v => v.Clinic).Include(v => v.User)
            .SingleOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();
        ViewBag.Services = await Db.VeterinarianServices.Where(x => x.VeterinarianId == id)
            .Select(x => x.Service!).ToListAsync();
        ViewBag.Hours = await Db.ClinicWorkingHours.Where(h => h.ClinicId == vet.ClinicId && !h.IsClosed).ToListAsync();
        ViewBag.Slots = await Db.VeterinarianAvailabilities.Where(a => a.VeterinarianId == id)
            .OrderBy(a => a.StartTime).ToListAsync();
        return View(vet);
    }

    private async Task<IActionResult> Editor(int id, VeterinarianForm input)
    {
        ViewBag.VetId = id;
        await ClinicsAsync(input.ClinicId);
        ViewBag.Services = await Db.Services.OrderBy(s => s.Name).ToListAsync();
        return View("Edit", input);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id = 0)
    {
        if (id == 0) return await Editor(0, new());
        var vet = await Db.Veterinarians.FindAsync(id);
        if (vet == null) return NotFound();
        return await Editor(id, new VeterinarianForm
        {
            ClinicId = vet.ClinicId, FullName = vet.FullName, Specialties = vet.Specialties,
            Biography = vet.Biography, IsActive = vet.IsActive,
            ServiceIds = await Db.VeterinarianServices.Where(x => x.VeterinarianId == id)
                .Select(x => x.ServiceId).ToArrayAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int id, VeterinarianForm input)
    {
        await using var tx = await Db.Database.BeginTransactionAsync();
        var vet = id == 0 ? new Veterinarian() : await Db.Veterinarians.FindAsync(id);
        if (vet == null) return NotFound();
        if (!await Db.Clinics.AnyAsync(c => c.Id == input.ClinicId)) Error("Klinik seçin.");
        if (id != 0 && vet.ClinicId != input.ClinicId &&
            (await Db.Appointments.AnyAsync(a => a.VeterinarianId == id) ||
             await Db.VeterinarianAvailabilities.AnyAsync(a => a.VeterinarianId == id)))
            Error("Randevusu veya müsaitlik kaydı olan hekimin kliniği değiştirilemez.");

        var selected = input.ServiceIds.Distinct().ToArray();
        var links = await Db.VeterinarianServices.Where(x => x.VeterinarianId == id).ToListAsync();
        var available = await Db.Services.Where(s => s.ClinicId == input.ClinicId && selected.Contains(s.Id)).ToListAsync();
        if (available.Count != selected.Length || available.Any(s => !s.IsActive && links.All(x => x.ServiceId != s.Id)))
            Error("Yalnızca seçili kliniğin aktif hizmetlerini ekleyebilirsiniz.");

        if (id == 0 && (string.IsNullOrWhiteSpace(input.Email) || string.IsNullOrEmpty(input.Password)
            || input.Password.Length < 12 || input.Password.Length > 128))
            Error("E-posta ve 12–128 karakterlik bir parola girin.");
        if (!ModelState.IsValid) return await Editor(id, input);

        if (id == 0)
        {
            var email = input.Email!.Trim();
            if (await users.FindByEmailAsync(email) != null || await users.FindByNameAsync(email) != null)
            {
                Error("Bu adres kullanımda. Yeni bir e-posta girin.");
                return await Editor(id, input);
            }

            var user = new IdentityUser { Email = email, UserName = email, EmailConfirmed = true };
            var result = await users.CreateAsync(user, input.Password!);
            if (!result.Succeeded)
            {
                Error("Hesap oluşturulamadı. Adresi kontrol edin. Parolada büyük ve küçük harf, rakam ve özel karakter kullanın.");
                return await Editor(id, input);
            }
            if (!(await users.AddToRoleAsync(user, "Veteriner")).Succeeded)
            {
                Error("Veteriner rolü atanamadı. Hesap kaydedilmedi.");
                return await Editor(id, input);
            }
            vet.UserId = user.Id;
            Db.Add(vet);
        }

        vet.FullName = input.FullName.Trim();
        vet.Specialties = input.Specialties.Trim();
        vet.Biography = input.Biography?.Trim();
        vet.ClinicId = input.ClinicId;
        vet.IsActive = input.IsActive;
        Db.RemoveRange(links.Where(x => !selected.Contains(x.ServiceId)));
        foreach (var serviceId in selected.Except(links.Select(x => x.ServiceId)))
            Db.Add(new VeterinarianService { Veterinarian = vet, ServiceId = serviceId });

        await Db.SaveChangesAsync();
        await tx.CommitAsync();
        return Notice("Hekim bilgileri kaydedildi.", vet.Id);
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        await using var tx = await Db.Database.BeginTransactionAsync();
        var vet = await Db.Veterinarians.FindAsync(id);
        if (vet == null) return NotFound();

        if (await Db.Appointments.AnyAsync(a => a.VeterinarianId == id) ||
            await Db.VeterinarianServices.AnyAsync(s => s.VeterinarianId == id) ||
            await Db.VeterinarianAvailabilities.AnyAsync(w => w.VeterinarianId == id))
            return Notice("Randevusu, hizmet bağlantısı veya müsaitliği olan hekim silinemez. Profili pasif yapabilirsiniz.", id, true);

        Db.Remove(vet);
        await Db.SaveChangesAsync();
        await tx.CommitAsync();
        return Notice("Hekim profili silindi. Kullanıcı hesabı korundu.");
    }

    [HttpPost]
    public async Task<IActionResult> Slot([FromRoute] int id, DayOfWeek? day, TimeOnly? start, TimeOnly? end, int? slotId)
    {
        if (!ModelState.IsValid || day == null || start == null || end == null || start >= end)
            return Notice("Günü ve saatleri kontrol edin. Bitiş başlangıçtan sonra olmalı.", id, true);
        await using var tx = await Db.Database.BeginTransactionAsync();
        var vet = await Db.Veterinarians.FindAsync(id);
        if (vet == null) return NotFound();
        var hours = await Db.ClinicWorkingHours.SingleOrDefaultAsync(h => h.ClinicId == vet.ClinicId && h.Day == day);
        if (hours == null || hours.IsClosed || start < hours.OpeningTime || end > hours.ClosingTime)
            return Notice("Saat aralığı kliniğin açık olduğu saatlerde olmalı.", id, true);

        var slots = await Db.VeterinarianAvailabilities.Where(a => a.VeterinarianId == id).ToListAsync();
        if (slots.Any(a => a.Id != slotId && a.Day == day && a.StartTime < end && start < a.EndTime))
            return Notice("Bu aralık başka bir müsaitlik ile çakışıyor.", id, true);

        var slot = slotId.HasValue ? slots.SingleOrDefault(a => a.Id == slotId)
            : new VeterinarianAvailability { VeterinarianId = id };
        if (slot == null) return NotFound();
        slot.Day = day.Value;
        slot.StartTime = start.Value;
        slot.EndTime = end.Value;
        if (!slotId.HasValue) Db.Add(slot);
        await Db.SaveChangesAsync();
        await tx.CommitAsync();
        return Notice("Müsaitlik kaydedildi.", id);
    }

    [HttpPost]
    public async Task<IActionResult> RemoveSlot([FromRoute] int id, int slotId)
    {
        var slot = await Db.VeterinarianAvailabilities.SingleOrDefaultAsync(a => a.VeterinarianId == id && a.Id == slotId);
        if (slot == null) return NotFound();
        Db.Remove(slot);
        await Db.SaveChangesAsync();
        return Notice("Müsaitlik kaldırıldı.", id);
    }
}
