using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoFarmer.Entities;

[Table("scan_logs")]
public class ScanLog
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("project_id")]
    public Guid ProjectId { get; set; }

    [Required]
    [Column("scan_mode")]
    public ScanMode ScanMode { get; set; }

    [Required]
    [Column("source_channel")]
    public SourceChannel SourceChannel { get; set; }

    [Required]
    [Column("gcs_image_url")]
    public string GcsImageUrl { get; set; } = string.Empty;

    [Column("extracted_metrics", TypeName = "jsonb")]
    public string? ExtractedMetricsJson { get; set; }

    [Required]
    [Column("problem_column")]
    public string ProblemColumn { get; set; } = string.Empty;

    [Required]
    [Column("solution_column")]
    public string SolutionColumn { get; set; } = string.Empty;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    [ForeignKey(nameof(ProjectId))]
    public FarmProject FarmProject { get; set; } = null!;

    public ICollection<MaintenanceSchedule> GeneratedSchedules { get; set; } = new List<MaintenanceSchedule>();
}