using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class ExaminationNote
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int AppointmentId { get; set; }

    public Appointment? Appointment { get; set; }

    [Required(ErrorMessage =
        "Muayene notu boş bırakılamaz.")]
    [StringLength(2000)]
    [Display(Name = "Muayene Bulguları")]
    public string Findings { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Teşhis")]
    public string? Diagnosis { get; set; }

    [StringLength(1000)]
    [Display(Name = "Tedavi ve Öneriler")]
    public string? Treatment { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Kontrol Tarihi")]
    public DateOnly? FollowUpDate { get; set; }

    [Display(Name = "Kayıt Oluşturma Tarihi")]
    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;
}
