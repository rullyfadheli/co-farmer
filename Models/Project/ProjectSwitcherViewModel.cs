using CoFarmer.Entities;

namespace CoFarmer.Models.Project;

public class ProjectItemDto
{
    public Guid Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public CropType CropType { get; set; }
    public string CropDisplayName => CropType switch
    {
        CropType.PepayaCalifornia => "Pepaya California",
        CropType.KakaoMerah => "Kakao Merah",
        CropType.Padi => "Padi",
        _ => CropType.ToString()
    };
    public int DaysAfterPlanting { get; set; }
}

public class ProjectSwitcherViewModel
{
    public ProjectItemDto? ActiveProject { get; set; }
    public List<ProjectItemDto> AllProjects { get; set; } = new();
}