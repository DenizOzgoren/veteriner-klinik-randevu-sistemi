using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;

namespace VetCare.Controllers;

[Authorize(Roles = "Üye")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class VaccinationsController(ApplicationDbContext db, UserManager<IdentityUser> users) : Controller
{
    private string? OwnerId => users.GetUserId(User);
    private IQueryable<Pet> MyPets => db.Pets.Where(p => p.OwnerId == OwnerId);
    private IQueryable<Vaccination> MyRecords => db.Vaccinations.Where(v => v.Pet!.OwnerId == OwnerId);

    private async Task<List<Pet>> LoadPets()
    {
        var pets = await MyPets.AsNoTracking().OrderBy(p => p.Name).ToListAsync();
        ViewBag.Pets = pets;
        return pets;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? petId, DoseStatus? status)
    {
        if (!ModelState.IsValid) return BadRequest();
        var pets = await LoadPets();
        IQueryable<Vaccination> query = MyRecords.AsNoTracking().Include(v => v.Pet);
        if (petId.HasValue)
        {
            if (!pets.Any(p => p.Id == petId)) return NotFound();
            query = query.Where(v => v.PetId == petId);
        }

        var records = await query.OrderByDescending(v => v.VaccinationDate).ThenByDescending(v => v.Id).ToListAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (status.HasValue)
            records = records.Where(v => Vaccination.GetDoseStatus(v.NextDoseDate, today) == status)
                .OrderBy(v => v.NextDoseDate).ToList();

        ViewBag.PetId = petId;
        ViewBag.Status = status;
        return View(records);
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var record = await MyRecords.AsNoTracking().Include(v => v.Pet).SingleOrDefaultAsync(v => v.Id == id);
        return record == null ? NotFound() : View(record);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id = 0, int? petId = null)
    {
        if (!ModelState.IsValid) return BadRequest();
        var pets = await LoadPets();
        if (id != 0)
        {
            var record = await MyRecords.AsNoTracking().SingleOrDefaultAsync(v => v.Id == id);
            return record == null ? NotFound() : View(record);
        }
        if (petId.HasValue && !pets.Any(p => p.Id == petId)) return NotFound();
        return View(new Vaccination { PetId = petId ?? 0, VaccinationDate = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int id,
        [FromForm, Bind("PetId,VaccineName,VaccinationDate,NextDoseDate,Notes")] Vaccination input)
    {
        if (ModelState[nameof(id)]?.Errors.Count > 0) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync();
        var record = id == 0 ? new Vaccination() : await MyRecords.SingleOrDefaultAsync(v => v.Id == id);
        if (record == null) return NotFound();

        var pet = await MyPets.AsNoTracking().SingleOrDefaultAsync(p => p.Id == input.PetId);
        if (pet == null && input.PetId > 0) return NotFound();
        if (pet == null)
            ModelState.AddModelError(nameof(input.PetId), "Bir hayvan seçin.");
        else if (input.VaccinationDate < pet.BirthDate)
            ModelState.AddModelError(nameof(input.VaccinationDate), "Aşı tarihi doğumdan önce olamaz.");

        if (!ModelState.IsValid)
        {
            input.Id = id;
            await LoadPets();
            return View(input);
        }

        record.PetId = input.PetId;
        record.VaccineName = input.VaccineName.Trim();
        record.VaccinationDate = input.VaccinationDate;
        record.NextDoseDate = input.NextDoseDate;
        record.Notes = input.Notes?.Trim();
        if (id == 0) db.Add(record);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Success"] = "Aşı bilgileri kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = record.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var deleted = await MyRecords.Where(v => v.Id == id).ExecuteDeleteAsync();
        if (deleted == 0) return NotFound();
        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
