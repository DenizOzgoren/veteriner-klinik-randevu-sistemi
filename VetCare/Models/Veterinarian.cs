using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetCare.Models;

public class Veterinarian
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int ClinicId { get; set; }

    public Clinic? Clinic { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public IdentityUser? User { get; set; }

    [Required(ErrorMessage = "Hekim adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Adı Soyadı")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(250)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Hekim Hakkında")]
    public string? Biography { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;
}
