using VetCare.Services;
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
public class AppointmentsController(ApplicationDbContext db, UserManager<IdentityUser> users,
    AppointmentService bookings) : Controller
{
    private string? OwnerId => users.GetUserId(User);
    private IQueryable<Pet> MyPets => db.Pets.AsNoTracking().Where(p => p.OwnerId == OwnerId);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await db.Appointments.AsNoTracking()
            .Where(a => a.Pet!.OwnerId == OwnerId)
            .Include(a => a.Pet).Include(a => a.Veterinarian)
            .Include(a => a.Service).ThenInclude(s => s!.Clinic)
            .OrderByDescending(a => a.StartTime).ToListAsync());
    }

    [HttpGet]
    public Task<IActionResult> Create([FromQuery] AppointmentForm input) => Editor(input, null);

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id, [FromQuery] AppointmentForm input)
    {
        if (OwnerId == null || !await bookings.Editable(OwnerId).AnyAsync(a => a.Id == id)) return NotFound();
        return await Editor(input, id);
    }

    private async Task<IActionResult> Editor(AppointmentForm input, int? editId)
    {
        ViewBag.EditId = editId;
        if (!ModelState.IsValid) return BadRequest();
        if (input.PetId == null || input.ServiceId == null)
        {
            var pets = await MyPets.OrderBy(p => p.Name).ToListAsync();
            if (input.PetId.HasValue && !pets.Any(p => p.Id == input.PetId)) return NotFound();
            ViewBag.Pets = pets;
            ViewBag.Services = await bookings.ActiveServices.OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name).ToListAsync();
            return View("Create", input);
        }

        var pet = await MyPets.SingleOrDefaultAsync(p => p.Id == input.PetId);
        if (pet == null) return NotFound();
        var service = await bookings.ActiveServices.SingleOrDefaultAsync(s => s.Id == input.ServiceId);
        if (service == null) return Unavailable(editId, "Hizmet artık kullanılamıyor. Lütfen tekrar seçin.");
        ViewBag.Pet = pet;
        ViewBag.Service = service;

        if (input.VeterinarianId == null || input.Date == null)
        {
            ViewBag.Providers = await bookings.Providers(service).OrderBy(v => v.FullName).ToListAsync();
            return View("Create", input);
        }

        var vet = await bookings.Providers(service).SingleOrDefaultAsync(v => v.Id == input.VeterinarianId);
        if (vet == null) return Unavailable(editId, "Hekim bu hizmet için uygun değil.");
        ViewBag.Vet = vet;
        var slots = await bookings.AvailableTimes(service, vet.Id, input.Date.Value, pet.Id, editId);
        if (input.Time.HasValue && !slots.Contains(input.Time.Value))
            return Unavailable(editId, "Seçilen saat artık uygun değil.", input);

        ViewBag.Slots = slots;
        return View("Create", input);
    }

    [HttpPost]
    public Task<IActionResult> Create([FromForm] AppointmentForm input, CancellationToken cancellationToken) =>
        Save(input, null, cancellationToken);

    [HttpPost]
    public Task<IActionResult> Edit([FromRoute] int id, [FromForm] AppointmentForm input, CancellationToken cancellationToken) =>
        Save(input, id, cancellationToken);

    private async Task<IActionResult> Save(AppointmentForm input, int? editId, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (OwnerId == null) return Forbid();
        var result = await bookings.BookAsync(OwnerId, input, editId, ct);
        if (result.Error == BookingError.Invalid) return BadRequest();
        if (result.Error == BookingError.NotFound) return NotFound();
        if (result.Error == BookingError.Conflict) return Unavailable(editId, result.Message!);

        TempData["Success"] = editId.HasValue
            ? "Randevu güncellendi ve yeniden onaya gönderildi."
            : "Randevu talebiniz oluşturuldu. Onay bekleniyor.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        if (OwnerId == null || await bookings.CancelAsync(OwnerId, id) == 0) return NotFound();
        TempData["Success"] = "Randevu iptal edildi. Kayıt geçmişinizde saklanacak.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Unavailable(int? editId, string message, AppointmentForm? input = null)
    {
        TempData["Error"] = message;
        return RedirectToAction(editId.HasValue ? nameof(Edit) : nameof(Create), new
        {
            id = editId, input?.PetId, input?.ServiceId, input?.VeterinarianId, Date = input?.Date?.ToString("yyyy-MM-dd")
        });
    }
}
