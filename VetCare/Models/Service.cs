using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class Service
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int ClinicId { get; set; }

    public Clinic? Clinic { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Hizmet Açıklaması")]
    public string? Description { get; set; }

    [Range(1, 480, ErrorMessage =
        "Hizmet süresi 1 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "1000000",
        ErrorMessage = "Geçerli bir ücret giriniz.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;
}
