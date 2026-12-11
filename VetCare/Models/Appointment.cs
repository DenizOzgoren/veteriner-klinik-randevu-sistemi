using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class Appointment
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    public Pet? Pet { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    public Veterinarian? Veterinarian { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    public Service? Service { get; set; }

    [Display(Name = "Randevu Başlangıç Tarihi ve Saati")]
    public DateTime StartTime { get; set; }

    [Display(Name = "Randevu Bitiş Tarihi ve Saati")]
    public DateTime EndTime { get; set; }

    [Range(1, 480)]
    [Display(Name = "Hizmet Süresi (Dakika)")]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    [Display(Name = "Randevu Ücreti (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Randevu Durumu")]
    [EnumDataType(typeof(AppointmentStatus))]
    public AppointmentStatus Status { get; set; }
        = AppointmentStatus.Pending;

    [StringLength(500)]
    [Display(Name = "Hayvan Sahibinin Notu")]
    public string? OwnerNote { get; set; }

    [StringLength(500)]
    [Display(Name = "Ret Nedeni")]
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;
}
