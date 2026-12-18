using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetCare.Contracts;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Services;

public enum BookingError { Invalid, NotFound, Conflict }
public record BookingResult(Appointment? Visit, BookingError? Error = null, string? Message = null);

public class AppointmentService(ApplicationDbContext db)
{
    public IQueryable<Service> ActiveServices => db.Services.AsNoTracking().Include(s => s.Clinic)
        .Where(s => s.IsActive && s.DurationMinutes >= 1 && s.DurationMinutes <= 480);

    public IQueryable<Veterinarian> Providers(Service service) =>
        db.Veterinarians.AsNoTracking().Where(v => v.IsActive && v.ClinicId == service.ClinicId &&
            db.VeterinarianServices.Any(link => link.VeterinarianId == v.Id && link.ServiceId == service.Id));

    public static IQueryable<VeterinarianDto> DirectoryQuery(IQueryable<Veterinarian> query) =>
        query.OrderBy(v => v.FullName).ThenBy(v => v.Id)
            .Select(v => new VeterinarianDto(v.Id, v.FullName, v.Specialties, v.ClinicId, v.Clinic!.Name));

    public async Task<List<AvailabilityDto>> AvailableProvidersAsync(Service service, DateOnly date,
        int? veterinarianId, int? petId, CancellationToken ct)
    {
        var query = Providers(service);
        if (veterinarianId.HasValue) query = query.Where(v => v.Id == veterinarianId);
        var vets = await AppointmentService.DirectoryQuery(query).ToListAsync(ct);
        var available = new List<AvailabilityDto>();
        foreach (var vet in vets)
        {
            var times = await AvailableTimes(service, vet.Id, date, petId);
            if (times.Count > 0) available.Add(new(vet, date, times));
        }
        return available;
    }

    public IQueryable<Appointment> Editable(string ownerId)
    {
        var now = DateTime.Now;
        return db.Appointments.Where(a => a.Pet!.OwnerId == ownerId && a.StartTime > now &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));
    }

    public async Task<BookingResult> BookAsync(string ownerId, AppointmentForm input, int? editId = null,
        CancellationToken ct = default)
    {
        if (input.PetId is not > 0 || input.ServiceId is not > 0 || input.VeterinarianId is not > 0 ||
            input.Date == null || input.Time == null || string.IsNullOrEmpty(ownerId))
            return new(null, BookingError.Invalid, "Hayvan, hizmet, hekim, tarih ve saat seçin.");

        // SQLite yazma kilidi, son uygunluk kontrolü ile kaydı birlikte korur.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var visit = editId.HasValue
            ? await Editable(ownerId).SingleOrDefaultAsync(a => a.Id == editId, ct)
            : new Appointment();
        if (visit == null || !await db.Pets.AnyAsync(p => p.Id == input.PetId && p.OwnerId == ownerId, ct))
            return new(null, BookingError.NotFound);

        var service = await ActiveServices.SingleOrDefaultAsync(s => s.Id == input.ServiceId, ct);
        if (service == null || !await Providers(service).AnyAsync(v => v.Id == input.VeterinarianId, ct))
            return new(null, BookingError.Conflict, "Hizmet veya hekim seçimi geçersiz. Lütfen tekrar seçin.");
        if (input.ReviewedTerms != null && input.ReviewedTerms != AppointmentForm.TermsFor(service))
            return new(null, BookingError.Conflict, "Hizmetin ücreti veya süresi değişti. Lütfen yeni bilgileri inceleyip saat seçin.");

        var slots = await AvailableTimes(service, input.VeterinarianId.Value, input.Date.Value, input.PetId, editId);
        var start = input.Date.Value.ToDateTime(input.Time.Value);
        if (!slots.Contains(input.Time.Value) || start <= DateTime.Now)
            return new(null, BookingError.Conflict, "Seçilen saat artık uygun değil. Başka bir saat seçin.");

        visit.PetId = input.PetId.Value;
        visit.VeterinarianId = input.VeterinarianId.Value;
        visit.ServiceId = service.Id;
        visit.StartTime = start;
        visit.EndTime = start.AddMinutes(service.DurationMinutes);
        visit.DurationMinutes = service.DurationMinutes;
        visit.Price = service.Price;
        visit.Status = AppointmentStatus.Pending;
        if (!editId.HasValue) db.Add(visit);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(visit);
    }

    public Task<int> CancelAsync(string ownerId, int id) =>
        Editable(ownerId).Where(a => a.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(a => a.Status, AppointmentStatus.Cancelled));

    public async Task<string?> DecideAsync(int id, ClaimsPrincipal actor, bool approve, string? reason)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var query = db.Appointments.Include(a => a.Service).AsQueryable();
        if (!actor.IsInRole("Admin"))
        {
            var vetUserId = actor.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!actor.IsInRole("Veteriner") || vetUserId == null) return null;
            query = query.Where(a => a.Veterinarian!.UserId == vetUserId && a.Veterinarian.IsActive);
        }
        var visit = await query.SingleOrDefaultAsync(a => a.Id == id);
        if (visit == null) return null;
        if (!approve && (string.IsNullOrWhiteSpace(reason) || reason.Length > 500))
            return "Ret nedeni 1–500 karakter olmalı.";
        if (visit.Status != AppointmentStatus.Pending || visit.StartTime <= DateTime.Now)
            return "Talep artık beklemiyor veya randevu saati geçti.";

        if (approve)
        {
            var service = visit.Service!;
            var date = DateOnly.FromDateTime(visit.StartTime);
            if (!service.IsActive || !await Providers(service).AnyAsync(v => v.Id == visit.VeterinarianId) ||
                !(await Schedule(service.ClinicId, visit.VeterinarianId, date, visit.PetId, id))
                    .Fits(visit.StartTime, visit.EndTime))
                return "Hizmet veya çalışma saatleri değişti. Randevu artık uygun değil.";
        }

        visit.Status = approve ? AppointmentStatus.Approved : AppointmentStatus.Rejected;
        visit.RejectionReason = approve ? null : reason;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return string.Empty;
    }

    private record Interval(DateTime Start, DateTime End);
    private record DaySchedule(List<Interval> Windows, List<Interval> Busy)
    {
        public bool Fits(DateTime start, DateTime end) =>
            Windows.Any(w => w.Start <= start && end <= w.End) &&
            !Busy.Any(b => b.Start < end && start < b.End);
    }

    private async Task<DaySchedule> Schedule(int clinicId, int vetId, DateOnly date, int? petId, int? excludeId)
    {
        var day = date.DayOfWeek;
        var hours = await db.ClinicWorkingHours.AsNoTracking().SingleOrDefaultAsync(h =>
            h.ClinicId == clinicId && h.Day == day && !h.IsClosed);
        if (hours == null) return new([], []);

        var open = date.ToDateTime(hours.OpeningTime);
        var close = date.ToDateTime(hours.ClosingTime);
        var windows = await db.VeterinarianAvailabilities.AsNoTracking()
            .Where(w => w.VeterinarianId == vetId && w.Day == day).ToListAsync();
        var busy = await db.Appointments.Where(a => a.Id != excludeId &&
                (a.VeterinarianId == vetId || a.PetId == petId) &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                a.StartTime < close && open < a.EndTime)
            .Select(a => new Interval(a.StartTime, a.EndTime)).ToListAsync();
        return new(windows.Select(w => new Interval(
            date.ToDateTime(w.StartTime > hours.OpeningTime ? w.StartTime : hours.OpeningTime),
            date.ToDateTime(w.EndTime < hours.ClosingTime ? w.EndTime : hours.ClosingTime))).ToList(), busy);
    }

    public async Task<List<TimeOnly>> AvailableTimes(Service service, int vetId, DateOnly date,
        int? petId = null, int? excludeId = null)
    {
        var now = DateTime.Now;
        if (date < DateOnly.FromDateTime(now)) return [];
        var schedule = await Schedule(service.ClinicId, vetId, date, petId, excludeId);
        var slots = new SortedSet<TimeOnly>();
        foreach (var window in schedule.Windows)
        {
            var last = window.End.AddMinutes(-service.DurationMinutes);
            if (window.Start > last) continue;
            var first = RoundUpToMinute(window.Start);
            // 15 dakikalık seçeneklere önceki randevunun tam bitişini de ekle.
            var starts = schedule.Busy.Where(b => b.End >= first && b.End <= last)
                .Select(b => RoundUpToMinute(b.End)).Where(t => t <= last).ToList();
            for (var minute = 0; minute <= (last - first).TotalMinutes; minute += 15)
                starts.Add(first.AddMinutes(minute));
            foreach (var start in starts)
                if (start > now && schedule.Fits(start, start.AddMinutes(service.DurationMinutes)))
                    slots.Add(TimeOnly.FromDateTime(start));
        }
        return slots.ToList();
    }

    private static DateTime RoundUpToMinute(DateTime value)
    {
        var remainder = value.Ticks % TimeSpan.TicksPerMinute;
        return remainder == 0 ? value : value.AddTicks(TimeSpan.TicksPerMinute - remainder);
    }
}
