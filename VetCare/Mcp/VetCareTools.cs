using System.ComponentModel;
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetCare.Contracts;
using VetCare.Data;
using VetCare.Services;
using VetCare.ViewModels;

namespace VetCare.Mcp;

[McpServerToolType]
public class VetCareTools(IHttpContextAccessor http, SignInManager<IdentityUser> signIn,
    ApplicationDbContext db, AppointmentService bookings, VaccinationService vaccines)
{
    private async Task<string> MemberId()
    {
        var principal = http.HttpContext?.User ?? throw new McpException("Oturum gerekli.");
        var user = await signIn.ValidateSecurityStampAsync(principal);
        if (user == null || await signIn.UserManager.IsLockedOutAsync(user) ||
            !await signIn.UserManager.IsInRoleAsync(user, "Üye"))
            throw new McpException("Üye oturumu geçersiz.");
        return user.Id;
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Hizmet ve tarih için uygun hekimleri ve başlangıç saatlerini getirir. Tarih YYYY-MM-DD biçimindedir.")]
    public async Task<List<AvailabilityDto>> Available(int hizmetId, DateOnly tarih, CancellationToken ct)
    {
        await MemberId();
        if (tarih < DateOnly.FromDateTime(DateTime.Today)) throw new McpException("Geçmiş tarih seçilemez.");
        var service = await bookings.ActiveServices.SingleOrDefaultAsync(s => s.Id == hizmetId, ct)
            ?? throw new McpException("Aktif hizmet bulunamadı.");
        return await bookings.AvailableProvidersAsync(service, tarih, null, null, ct);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Üyenin hayvanının aşı geçmişini ve sonraki doz durumunu listeler. Aynı adlı hayvanlar ayrı gösterilir.")]
    public async Task<object> Calendar(string hayvanAdi, CancellationToken ct)
    {
        var owner = await MemberId();
        if (string.IsNullOrWhiteSpace(hayvanAdi)) throw new McpException("Hayvan adını belirtin.");
        var pets = await db.Pets.Where(p => p.OwnerId == owner).Select(p => new { p.Id, p.Name }).ToListAsync(ct);
        var compare = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);
        var matches = pets.Where(p => compare.Equals(p.Name, hayvanAdi.Trim())).ToList();
        if (matches.Count == 0) throw new McpException("Hayvan bulunamadı.");
        var today = DateOnly.FromDateTime(DateTime.Today);
        var result = new List<object>();
        foreach (var pet in matches)
        {
            var history = await vaccines.HistoryAsync(owner, pet.Id, ct: ct);
            result.Add(new { hayvanId = pet.Id, hayvanAdi = pet.Name, asilar = history?.Select(v => new
            {
                asi = v.VaccineName, tarih = v.VaccinationDate, sonrakiDoz = v.NextDoseDate,
                durum = VaccinationService.GetDoseStatus(v.NextDoseDate, today).ToString()
            }) });
        }
        return result;
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
    [Description("Üyenin kendi hayvanı için onay bekleyen randevu kaydeder. Tarih YYYY-MM-DD, saat HH:mm biçimindedir.")]
    public async Task<AppointmentDto> Book(int hayvanId, int hizmetId, int veterinerId, DateOnly tarih,
        TimeOnly saat, CancellationToken ct)
    {
        var owner = await MemberId();
        var result = await bookings.BookAsync(owner, new AppointmentForm
        {
            PetId = hayvanId, ServiceId = hizmetId, VeterinarianId = veterinerId, Date = tarih, Time = saat
        }, ct: ct);
        if (result.Visit == null) throw new McpException(result.Message ?? "Hayvan bulunamadı.");
        return AppointmentDto.From(result.Visit);
    }
}
