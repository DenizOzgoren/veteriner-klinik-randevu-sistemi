using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class VeterinarianService
{
    [Range(1, int.MaxValue)]
    public int VeterinarianId { get; set; }

    public Veterinarian? Veterinarian { get; set; }

    [Range(1, int.MaxValue)]
    public int ServiceId { get; set; }

    public Service? Service { get; set; }
}
