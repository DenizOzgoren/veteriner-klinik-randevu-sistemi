using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public enum DoseStatus { Overdue, Upcoming, Later, NoNextDose }

public class Vaccination : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int PetId { get; set; }

    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Aşı Tarihi")]
    public DateOnly VaccinationDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Notes { get; set; }

    public static DoseStatus GetDoseStatus(DateOnly? nextDose, DateOnly today)
    {
        if (nextDose is null) return DoseStatus.NoNextDose;
        if (nextDose < today) return DoseStatus.Overdue;
        return nextDose <= today.AddDays(30) ? DoseStatus.Upcoming : DoseStatus.Later;
    }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (VaccinationDate == default ||
            VaccinationDate >
            DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Geçerli bir aşı tarihi giriniz.",
                new[] { nameof(VaccinationDate) });
        }

        if (NextDoseDate.HasValue &&
            NextDoseDate.Value <= VaccinationDate)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi aşı tarihinden sonra olmalıdır.",
                new[] { nameof(NextDoseDate) });
        }
    }
}
