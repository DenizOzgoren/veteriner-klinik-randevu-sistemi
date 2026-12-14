using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class VeterinarianForm
{
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Hekimin adını ve soyadını girin.")]
    [StringLength(100, ErrorMessage = "Ad ve soyad en fazla 100 karakter olabilir.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Uzmanlık alanı gerekli.")]
    [StringLength(250, ErrorMessage = "Uzmanlık alanı en fazla 250 karakter olabilir.")]
    public string Specialties { get; set; } = "";

    [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
    public string? Biography { get; set; }
    public bool IsActive { get; set; } = true;
    public int[] ServiceIds { get; set; } = [];

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    public string? Email { get; set; }

    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor.")]
    public string? ConfirmPassword { get; set; }
}
