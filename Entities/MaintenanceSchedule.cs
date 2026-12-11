using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoFarmer.Entities;

[Table("maintenance_schedules")]
public class MaintenanceSchedule
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("project_id")]
    public Guid ProjectId { get; set; }

    [Column("source_scan_id")]
    public Guid? SourceScanId { get; set; }

    [Required]
    [Column("category")]
    public ScheduleCategory Category { get; set; }

    [Required, MaxLength(150)]
    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Column("description")]
    public string? Description { get; set; }

    [Required]
    [Column("scheduled_date")]
    public DateTime ScheduledDate { get; set; }

    [MaxLength(200)]
    [Column("google_event_id")]
    public string? GoogleEventId { get; set; }

    [Column("is_completed")]
    public bool IsCompleted { get; set; } = false;

    [Column("completed_at")]
    public DateTime? CompletedAt { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    [ForeignKey(nameof(ProjectId))]
    public FarmProject FarmProject { get; set; } = null!;

    [ForeignKey(nameof(SourceScanId))]
    public ScanLog? SourceScanLog { get; set; }
}