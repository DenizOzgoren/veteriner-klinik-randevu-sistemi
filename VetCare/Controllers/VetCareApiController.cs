using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Contracts;
using VetCare.Data;
using VetCare.Models;
using VetCare.Services;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "Üye,Veteriner,Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class VetCareApiController(ApplicationDbContext db, UserManager<IdentityUser> users,
    AppointmentService bookings, VaccinationService vaccines) : ControllerBase
{
    private string? UserId => users.GetUserId(User);

    private static IQueryable<VeterinarianDto> DirectoryQuery(IQueryable<Veterinarian> query) =>
        query.OrderBy(v => v.FullName).ThenBy(v => v.Id)
            .Select(v => new VeterinarianDto(v.Id, v.FullName, v.Specialties, v.ClinicId, v.Clinic!.Name));

    [HttpGet("veterinarians")]
    public async Task<ActionResult<List<VeterinarianDto>>> Veterinarians(
        [FromQuery, Range(1, int.MaxValue)] int? clinicId,
        [FromQuery, Range(1, int.MaxValue)] int? serviceId,
        [FromQuery, StringLength(100)] string? q, CancellationToken ct)
    {
        var query = db.Veterinarians.AsNoTracking().Where(v => v.IsActive);
        if (serviceId.HasValue)
        {
            var service = await bookings.ActiveServices.SingleOrDefaultAsync(s => s.Id == serviceId, ct);
            if (service == null) return NotFound();
            query = bookings.Providers(service);
        }
        if (clinicId.HasValue) query = query.Where(v => v.ClinicId == clinicId);
        var vets = await DirectoryQuery(query).ToListAsync(ct);
        if (string.IsNullOrWhiteSpace(q)) return vets;

        // SQLite Türkçe harflerde büyük/küçük harf eşlemesini tam desteklemiyor.
        var compare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        return vets.Where(v => compare.IndexOf(v.FullName, q.Trim(), CompareOptions.IgnoreCase) >= 0 ||
            compare.IndexOf(v.Specialties, q.Trim(), CompareOptions.IgnoreCase) >= 0).ToList();
    }

    [HttpGet("availability")]
    public async Task<ActionResult<List<AvailabilityDto>>> Availability(
        [FromQuery, Range(1, int.MaxValue)] int serviceId, [FromQuery] DateOnly date,
        [FromQuery, Range(1, int.MaxValue)] int? veterinarianId,
        [FromQuery, Range(1, int.MaxValue)] int? petId, CancellationToken ct)
    {
        if (serviceId <= 0 || date < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest("Geçerli bir hizmet ve bugünden önce olmayan bir tarih girin.");
        if (petId.HasValue)
        {
            if (!User.IsInRole("Üye") || UserId == null) return Forbid();
            if (!await db.Pets.AnyAsync(p => p.Id == petId && p.OwnerId == UserId, ct)) return NotFound();
        }

        var service = await bookings.ActiveServices.SingleOrDefaultAsync(s => s.Id == serviceId, ct);
        if (service == null) return NotFound();
        var query = bookings.Providers(service);
        if (veterinarianId.HasValue) query = query.Where(v => v.Id == veterinarianId);
        var vets = await DirectoryQuery(query).ToListAsync(ct);
        var available = new List<AvailabilityDto>();
        foreach (var vet in vets)
        {
            var times = await bookings.AvailableTimes(service, vet.Id, date, petId);
            if (times.Count > 0) available.Add(new(vet, date, times));
        }
        return available;
    }

    [Authorize(Roles = "Üye")]
    [HttpGet("pets/{petId:int:min(1)}/vaccinations")]
    public Task<ActionResult<List<VaccinationDto>>> History(int petId, CancellationToken ct) =>
        Vaccinations(petId, null, ct);

    [Authorize(Roles = "Üye")]
    [HttpGet("pets/{petId:int:min(1)}/vaccinations/upcoming")]
    public Task<ActionResult<List<VaccinationDto>>> Upcoming(int petId, CancellationToken ct) =>
        Vaccinations(petId, DoseStatus.Upcoming, ct);

    private async Task<ActionResult<List<VaccinationDto>>> Vaccinations(int petId, DoseStatus? status, CancellationToken ct)
    {
        if (UserId == null) return Forbid();
        var records = await vaccines.HistoryAsync(UserId, petId, status, ct);
        if (records == null) return NotFound();
        var today = DateOnly.FromDateTime(DateTime.Today);
        return records.Select(v => new VaccinationDto(v.Id, v.PetId, v.VaccineName, v.VaccinationDate,
            v.NextDoseDate, v.Notes, VaccinationService.GetDoseStatus(v.NextDoseDate, today).ToString())).ToList();
    }

    [Authorize(Roles = "Üye")]
    [HttpGet("antiforgery")]
    public IActionResult Antiforgery([FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { tokens.HeaderName, tokens.RequestToken });
    }

    [Authorize(Roles = "Üye")]
    [HttpGet("appointments/{id:int:min(1)}")]
    public async Task<ActionResult<AppointmentDto>> Appointment(int id, CancellationToken ct)
    {
        if (UserId == null) return Forbid();
        var visit = await db.Appointments.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == UserId, ct);
        return visit == null ? NotFound() : AppointmentDto.From(visit);
    }

    [Authorize(Roles = "Üye")]
    [ValidateAntiForgeryToken]
    [HttpPost("appointments")]
    [Consumes("application/json")]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] AppointmentForm request, CancellationToken ct)
    {
        if (UserId == null) return Forbid();
        var result = await bookings.BookAsync(UserId, request, ct: ct);
        if (result.Error == BookingError.Invalid) return BadRequest(result.Message);
        if (result.Error == BookingError.NotFound) return NotFound();
        if (result.Error == BookingError.Conflict) return Conflict(result.Message);

        var dto = AppointmentDto.From(result.Visit!);
        return CreatedAtAction(nameof(Appointment), new { id = dto.Id }, dto);
    }
}
