using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;

namespace VetCare.Services;

public class VaccinationService(ApplicationDbContext db)
{
    public static DoseStatus GetDoseStatus(DateOnly? nextDose, DateOnly today)
    {
        if (nextDose is null) return DoseStatus.NoNextDose;
        if (nextDose < today) return DoseStatus.Overdue;
        return nextDose <= today.AddDays(30) ? DoseStatus.Upcoming : DoseStatus.Later;
    }

    public IQueryable<Vaccination> Owned(string ownerId) =>
        db.Vaccinations.Where(v => v.Pet!.OwnerId == ownerId);

    public async Task<List<Vaccination>?> HistoryAsync(string ownerId, int? petId,
        DoseStatus? status = null, CancellationToken ct = default)
    {
        var query = Owned(ownerId).AsNoTracking().Include(v => v.Pet).AsQueryable();
        if (petId.HasValue)
        {
            if (!await db.Pets.AnyAsync(p => p.Id == petId && p.OwnerId == ownerId, ct)) return null;
            query = query.Where(v => v.PetId == petId);
        }

        var records = await query.OrderByDescending(v => v.VaccinationDate)
            .ThenByDescending(v => v.Id).ToListAsync(ct);
        if (!status.HasValue) return records;
        var today = DateOnly.FromDateTime(DateTime.Today);
        return records.Where(v => GetDoseStatus(v.NextDoseDate, today) == status)
            .OrderBy(v => v.NextDoseDate).ToList();
    }

    public async Task<Dictionary<DoseStatus, int>> SummaryAsync(string ownerId)
    {
        var dates = await Owned(ownerId).Select(v => v.NextDoseDate).ToListAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        return dates.CountBy(date => GetDoseStatus(date, today)).ToDictionary();
    }
}
