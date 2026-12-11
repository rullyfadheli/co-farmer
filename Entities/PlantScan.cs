using System.ComponentModel.DataAnnotations;

namespace CoFarmer.Entities;

public enum ScanModeType
{
    DiseaseAndPest = 1,
    MeasurementTool = 2,
    FertilizerEvaluation = 3
}

public class PlantScan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public FarmProject FarmProject { get; set; } = null!;

    public ScanModeType ScanMode { get; set; }

    [Required]
    [MaxLength(500)]
    public string ImageUrl { get; set; } = string.Empty;

    [Required]
    public string DetectedIssue { get; set; } = string.Empty;

    [Required]
    public string SolutionAndDosage { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? FollowUpScheduleLabel { get; set; }

    public Guid? GeneratedScheduleId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}