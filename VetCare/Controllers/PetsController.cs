using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = "Üye")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PetsController(ApplicationDbContext db, UserManager<IdentityUser> users) : Controller
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private string? OwnerId => users.GetUserId(User);
    private IQueryable<Pet> MyPets => db.Pets.Where(p => p.OwnerId == OwnerId);

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? species)
    {
        var pets = await MyPets.AsNoTracking().ToListAsync();
        var comparer = StringComparer.Create(Turkish, true);
        ViewBag.Species = pets.Select(p => p.Species).Distinct(comparer).Order(comparer).ToList();
        ViewBag.SelectedSpecies = species;
        ViewBag.Search = q;
        return View(pets.Where(p =>
            (string.IsNullOrWhiteSpace(species) || comparer.Equals(p.Species, species)) &&
            (string.IsNullOrWhiteSpace(q) || Turkish.CompareInfo.IndexOf(p.Name, q.Trim(), CompareOptions.IgnoreCase) >= 0))
            .OrderBy(p => p.Name, comparer).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var pet = await MyPets.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id);
        if (pet == null) return NotFound();
        ViewBag.Vaccinations = await db.Vaccinations.AsNoTracking()
            .Where(v => v.PetId == id && v.Pet!.OwnerId == OwnerId)
            .OrderByDescending(v => v.VaccinationDate).ThenByDescending(v => v.Id).ToListAsync();
        ViewBag.Examinations = await db.ExaminationNotes.AsNoTracking()
            .Include(n => n.Appointment).ThenInclude(a => a!.Veterinarian)
            .Include(n => n.Appointment).ThenInclude(a => a!.Service)
            .Where(n => n.Appointment!.PetId == id && n.Appointment.Pet!.OwnerId == OwnerId &&
                n.Appointment.Status == AppointmentStatus.Completed)
            .OrderByDescending(n => n.Appointment!.StartTime).ToListAsync();
        return View(pet);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id = 0)
    {
        if (!ModelState.IsValid) return NotFound();
        if (id == 0) return View(new PetForm());
        var pet = await MyPets.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id);
        if (pet == null) return NotFound();
        return View(new PetForm
        {
            Name = pet.Name, Species = pet.Species, Breed = pet.Breed,
            BirthDate = pet.BirthDate, Weight = pet.Weight.ToString(Turkish)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int id, [FromForm] PetForm input)
    {
        var ownerId = OwnerId;
        if (string.IsNullOrEmpty(ownerId)) return Forbid();
        if (ModelState[nameof(id)]?.Errors.Count > 0) return NotFound();

        await using var tx = await db.Database.BeginTransactionAsync();
        var pet = id == 0 ? new Pet { OwnerId = ownerId } : await MyPets.SingleOrDefaultAsync(p => p.Id == id);
        if (pet == null) return NotFound();
        if (id != 0 && input.BirthDate is DateOnly birth &&
            await db.Vaccinations.AnyAsync(v => v.PetId == id && v.Pet!.OwnerId == ownerId && v.VaccinationDate < birth))
            ModelState.AddModelError(nameof(input.BirthDate), "Doğum tarihi kayıtlı bir aşıdan sonra olamaz.");

        if (id != 0 && input.BirthDate is DateOnly date &&
            await db.Appointments.AnyAsync(a => a.PetId == id && a.StartTime < date.ToDateTime(TimeOnly.MinValue)))
            ModelState.AddModelError(nameof(input.BirthDate), "Doğum tarihi kayıtlı bir randevudan sonra olamaz.");
        if (!ModelState.IsValid) return View(input);
        pet.Name = input.Name.Trim();
        pet.Species = input.Species.Trim();
        pet.Breed = input.Breed.Trim();
        pet.BirthDate = input.BirthDate!.Value;
        pet.Weight = input.WeightInKg();
        if (id == 0) db.Add(pet);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Success"] = id == 0 ? "Hayvan profili oluşturuldu." : "Profil güncellendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var pet = await MyPets.SingleOrDefaultAsync(p => p.Id == id);
        if (pet == null) return NotFound();

        if (await db.Vaccinations.AnyAsync(v => v.PetId == id && v.Pet!.OwnerId == OwnerId) ||
            await db.Appointments.AnyAsync(a => a.PetId == id && a.Pet!.OwnerId == OwnerId))
        {
            TempData["Error"] = "Aşı veya randevu kaydı bulunan hayvan silinemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        db.Remove(pet);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Success"] = "Hayvan profili silindi.";
        return RedirectToAction(nameof(Index));
    }
}
