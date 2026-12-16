using VetCare.Models;

namespace VetCare.ViewModels;

// Yalnızca üyenin seçebileceği alanlar.
public class AppointmentForm
{
    public int? PetId { get; set; }
    public int? ServiceId { get; set; }
    public int? VeterinarianId { get; set; }
    public DateOnly? Date { get; set; }
    public TimeOnly? Time { get; set; }

    // Yalnızca özet ile güncel hizmeti karşılaştırmak için kullanılır.
    public string? ReviewedTerms { get; set; }

    public static string TermsFor(Service service) =>
        FormattableString.Invariant($"{service.Id}/{service.DurationMinutes}/{service.Price:G29}");
}
