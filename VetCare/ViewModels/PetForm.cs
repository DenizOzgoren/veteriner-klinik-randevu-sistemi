using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace VetCare.ViewModels;

public class PetForm : IValidatableObject
{
    [Required(ErrorMessage = "Hayvanın adını girin.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Hayvanın türünü girin.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    public string Species { get; set; } = "";

    [Required(ErrorMessage = "Irk bilgisini girin.")]
    [StringLength(100, ErrorMessage = "Irk en fazla 100 karakter olabilir.")]
    public string Breed { get; set; } = "";

    [Required(ErrorMessage = "Doğum tarihini girin.")]
    [DataType(DataType.Date)]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Ağırlığı girin.")]
    public string Weight { get; set; } = "";

    // Ondalık ayırıcı olarak hem virgül hem nokta kabul edilir.
    public double WeightInKg() =>
        double.TryParse(Weight?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var kg) ? kg : 0;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate == DateOnly.MinValue || BirthDate > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Geçerli bir doğum tarihi girin.", [nameof(BirthDate)]);

        if (!(WeightInKg() is >= 0.01 and <= 1000))
            yield return new ValidationResult("Ağırlık 0,01 ile 1000 kg arasında olmalı.", [nameof(Weight)]);
    }
}
