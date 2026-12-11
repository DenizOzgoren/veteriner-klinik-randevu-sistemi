using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class ClinicWorkingHour : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int ClinicId { get; set; }

    public Clinic? Clinic { get; set; }

    [Display(Name = "Çalışma Günü")]
    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek Day { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly OpeningTime { get; set; }

    [Display(Name = "Kapanış Saati")]
    public TimeOnly ClosingTime { get; set; }

    [Display(Name = "Kapalı")]
    public bool IsClosed { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (!IsClosed && ClosingTime <= OpeningTime)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(ClosingTime) });
        }
    }
}
