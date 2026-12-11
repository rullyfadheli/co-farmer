using CoFarmer.Entities;

namespace CoFarmer.Models.Scan;

public class SignedUploadResultDto
{
    public string UploadUrl { get; set; } = string.Empty;
    public string PublicUrl { get; set; } = string.Empty;
    public string ObjectName { get; set; } = string.Empty;
}

public class AutoScheduleItemDto
{
    public ScheduleCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public int DaysFromNow { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public class GeminiScanResultDto
{
    public string ProblemColumn { get; set; } = string.Empty;
    public string SolutionColumn { get; set; } = string.Empty;
    public string? ExtractedMetricsJson { get; set; }
    public List<AutoScheduleItemDto> AutoSchedules { get; set; } = new();
}

public class ScanHistoryItemDto
{
    public Guid Id { get; set; }
    public ScanModeType ScanMode { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string DetectedIssue { get; set; } = string.Empty;
    public string SolutionAndDosage { get; set; } = string.Empty;
    public string? FollowUpScheduleLabel { get; set; }
    public DateTime CreatedAtLocal { get; set; }

    public string ModeLabel => ScanMode switch
    {
        ScanModeType.DiseaseAndPest => "Deteksi Penyakit & Hama",
        ScanModeType.MeasurementTool => "Analisa Alat Ukur (pH & Suhu)",
        ScanModeType.FertilizerEvaluation => "Evaluasi Serapan Pupuk",
        _ => "Analisa Tanaman"
    };
}

public class ScanPageViewModel
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public CropType CropType { get; set; }
    public int DaysAfterPlanting { get; set; }
    public string GrowthStage { get; set; } = string.Empty;
    public bool IsGoogleCalendarConnected { get; set; }
    public List<ScanHistoryItemDto> History { get; set; } = new();

    public string CropDisplayName => CropType switch
    {
        CropType.PepayaCalifornia => "Pepaya California",
        CropType.KakaoMerah => "Kakao Merah",
        CropType.Padi => "Padi",
        _ => CropType.ToString()
    };
}