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
public class AppointmentsController(ApplicationDbContext db, UserManager<IdentityUser> users) : Controller
{
    private string? OwnerId => users.GetUserId(User);
    private IQueryable<Pet> MyPets => db.Pets.AsNoTracking().Where(p => p.OwnerId == OwnerId);
    private IQueryable<Service> Services => db.Services.AsNoTracking().Include(s => s.Clinic)
        .Where(s => s.IsActive && s.DurationMinutes >= 1 && s.DurationMinutes <= 480);

    private IQueryable<Veterinarian> Providers(Service service) =>
        db.Veterinarians.AsNoTracking().Where(v => v.IsActive && v.ClinicId == service.ClinicId &&
            db.VeterinarianServices.Any(link => link.VeterinarianId == v.Id && link.ServiceId == service.Id));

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
    public async Task<IActionResult> Create([FromQuery] AppointmentForm input)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (input.PetId == null || input.ServiceId == null)
        {
            var pets = await MyPets.OrderBy(p => p.Name).ToListAsync();
            if (input.PetId.HasValue && !pets.Any(p => p.Id == input.PetId)) return NotFound();
            ViewBag.Pets = pets;
            ViewBag.Services = await Services.OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name).ToListAsync();
            return View(input);
        }

        var pet = await MyPets.SingleOrDefaultAsync(p => p.Id == input.PetId);
        if (pet == null) return NotFound();
        var service = await Services.SingleOrDefaultAsync(s => s.Id == input.ServiceId);
        if (service == null) return Unavailable("Hizmet artık kullanılamıyor. Lütfen tekrar seçin.");
        ViewBag.Pet = pet;
        ViewBag.Service = service;

        if (input.VeterinarianId == null || input.Date == null)
        {
            ViewBag.Providers = await Providers(service).OrderBy(v => v.FullName).ToListAsync();
            return View(input);
        }

        var vet = await Providers(service).SingleOrDefaultAsync(v => v.Id == input.VeterinarianId);
        if (vet == null) return Unavailable("Hekim bu hizmet için uygun değil.");
        ViewBag.Vet = vet;
        var slots = await AvailableTimes(service, vet.Id, input.Date.Value);
        if (input.Time.HasValue && !slots.Contains(input.Time.Value))
            return Unavailable("Seçilen saat artık uygun değil.", input);

        ViewBag.Slots = slots;
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] AppointmentForm input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || input.PetId == null || input.ServiceId == null ||
            input.VeterinarianId == null || input.Date == null || input.Time == null)
            return BadRequest();

        // SQLite yazma işlemini kontrol öncesinde başlatır, eşzamanlı kayıtları sıraya alır.
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await MyPets.AnyAsync(p => p.Id == input.PetId, cancellationToken)) return NotFound();

        var service = await Services.SingleOrDefaultAsync(s => s.Id == input.ServiceId, cancellationToken);
        if (service == null || !await Providers(service).AnyAsync(v => v.Id == input.VeterinarianId, cancellationToken))
            return Unavailable("Hizmet veya hekim seçimi geçersiz. Lütfen tekrar seçin.");

        if (input.ReviewedTerms != null && input.ReviewedTerms != AppointmentForm.TermsFor(service))
            return Unavailable("Hizmetin ücreti veya süresi değişti. Lütfen yeni bilgileri inceleyip saat seçin.", input);

        var slots = await AvailableTimes(service, input.VeterinarianId.Value, input.Date.Value);
        var start = input.Date.Value.ToDateTime(input.Time.Value);
        if (!slots.Contains(input.Time.Value) || start <= DateTime.Now)
            return Unavailable("Seçilen saat artık uygun değil. Başka bir saat seçin.", input);

        db.Appointments.Add(new Appointment
        {
            PetId = input.PetId.Value,
            VeterinarianId = input.VeterinarianId.Value,
            ServiceId = service.Id,
            StartTime = start,
            EndTime = start.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        TempData["Success"] = "Randevu talebiniz oluşturuldu. Hekim onayı bekleniyor.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Unavailable(string message, AppointmentForm? input = null)
    {
        TempData["Error"] = message;
        if (input == null) return RedirectToAction(nameof(Create));
        return RedirectToAction(nameof(Create), new
        {
            input.PetId, input.ServiceId, input.VeterinarianId, Date = input.Date?.ToString("yyyy-MM-dd")
        });
    }

    private static DateTime RoundUpToMinute(DateTime value)
    {
        var remainder = value.Ticks % TimeSpan.TicksPerMinute;
        return remainder == 0 ? value : value.AddTicks(TimeSpan.TicksPerMinute - remainder);
    }

    private async Task<List<TimeOnly>> AvailableTimes(Service service, int vetId, DateOnly date)
    {
        var now = DateTime.Now;
        if (date < DateOnly.FromDateTime(now)) return [];
        var day = date.DayOfWeek;
        var hours = await db.ClinicWorkingHours.AsNoTracking().SingleOrDefaultAsync(h =>
            h.ClinicId == service.ClinicId && h.Day == day && !h.IsClosed);
        if (hours == null) return [];

        var windows = await db.VeterinarianAvailabilities.AsNoTracking()
            .Where(w => w.VeterinarianId == vetId && w.Day == day).ToListAsync();
        var open = date.ToDateTime(hours.OpeningTime);
        var close = date.ToDateTime(hours.ClosingTime);
        var busy = await db.Appointments.Where(a => a.VeterinarianId == vetId &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                a.StartTime < close && open < a.EndTime)
            .Select(a => new { a.StartTime, a.EndTime }).ToListAsync();

        var slots = new SortedSet<TimeOnly>();
        foreach (var window in windows)
        {
            var first = date.ToDateTime(window.StartTime > hours.OpeningTime ? window.StartTime : hours.OpeningTime);
            var last = date.ToDateTime(window.EndTime < hours.ClosingTime ? window.EndTime : hours.ClosingTime)
                .AddMinutes(-service.DurationMinutes);
            // Formdaki saatler dakika hassasiyetinde. Saniyeli başlangıcı ileri yuvarla.
            if (first > last) continue;
            first = RoundUpToMinute(first);

            // 15 dakikalık seçeneklere, önceki randevunun tam bitişini de ekle.
            var starts = busy.Where(a => a.EndTime >= first && a.EndTime <= last)
                .Select(a => RoundUpToMinute(a.EndTime)).Where(t => t <= last).ToList();
            for (var minute = 0; minute <= (last - first).TotalMinutes; minute += 15)
                starts.Add(first.AddMinutes(minute));
            foreach (var start in starts)
            {
                if (start <= now) continue;
                var end = start.AddMinutes(service.DurationMinutes);
                if (!busy.Any(a => a.StartTime < end && start < a.EndTime))
                    slots.Add(TimeOnly.FromDateTime(start));
            }
        }
        return slots.ToList();
    }
}
