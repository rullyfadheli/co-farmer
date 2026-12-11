using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoFarmer.Entities;

[Table("farm_projects")]
public class FarmProject
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("user_id")]
    public Guid UserId { get; set; }

    [Required, MaxLength(100)]
    [Column("project_name")]
    public string ProjectName { get; set; } = string.Empty;

    [Required]
    [Column("crop_type")]
    public CropType CropType { get; set; }

    [Required]
    [Column("planted_date")]
    public DateOnly PlantedDate { get; set; }

    [Column("land_notes")]
    public string? LandNotes { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    public ICollection<ScanLog> ScanLogs { get; set; } = new List<ScanLog>();
    public ICollection<MaintenanceSchedule> MaintenanceSchedules { get; set; } = new List<MaintenanceSchedule>();
}