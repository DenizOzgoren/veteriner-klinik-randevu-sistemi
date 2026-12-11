using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class VeterinarianAvailability : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int VeterinarianId { get; set; }

    public Veterinarian? Veterinarian { get; set; }

    [Display(Name = "Müsait Olduğu Gün")]
    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek Day { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(EndTime) });
        }
    }
}
