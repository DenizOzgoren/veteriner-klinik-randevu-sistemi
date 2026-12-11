using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetCare.Models;

public class Pet : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    public IdentityUser? Owner { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Hayvanın Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan türü zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; }

    [Range(0.01, 1000, ErrorMessage =
        "Geçerli bir kilo değeri giriniz.")]
    [Display(Name = "Kilo (kg)")]
    public double Weight { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (BirthDate == default ||
            BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Geçerli bir doğum tarihi giriniz.",
                new[] { nameof(BirthDate) });
        }
    }
}
