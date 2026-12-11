using System.ComponentModel.DataAnnotations;

namespace CoFarmer.Models.Auth;

public class RegisterRequestDto
{
    [Required(ErrorMessage = "Nama lengkap wajib diisi.")]
    [MaxLength(100)]
    [Display(Name = "Nama Lengkap")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email wajib diisi.")]
    [EmailAddress(ErrorMessage = "Format email tidak valid.")]
    [MaxLength(150)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kata sandi wajib diisi.")]
    [MinLength(8, ErrorMessage = "Kata sandi minimal 8 karakter.")]
    [DataType(DataType.Password)]
    [Display(Name = "Kata Sandi")]
    public string Password { get; set; } = string.Empty;


    [Required(ErrorMessage = "Kode API Key pendaftaran wajib diisi.")]
    [Display(Name = "Kode API Key Undangan")]
    public string RegistrationApiKey { get; set; } = string.Empty;
}