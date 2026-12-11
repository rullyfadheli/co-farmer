using System.ComponentModel.DataAnnotations;
using CoFarmer.Entities;

namespace CoFarmer.Models.Project;

public class CreateProjectDto
{
    [Required(ErrorMessage = "Nama kebun / project wajib diisi.")]
    [MaxLength(100)]
    [Display(Name = "Nama Kebun / Project")]
    public string ProjectName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Pilih salah satu jenis tanaman.")]
    [Display(Name = "Jenis Tanaman")]
    public CropType CropType { get; set; } = CropType.PepayaCalifornia;

    [Required(ErrorMessage = "Tanggal tanam awal wajib diisi.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tanggal Tanam Awal")]
    public DateOnly PlantedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [MaxLength(500)]
    [Display(Name = "Catatan Kondisi Lahan (Opsional)")]
    public string? LandNotes { get; set; }

    public bool HasExistingProjects { get; set; }
}