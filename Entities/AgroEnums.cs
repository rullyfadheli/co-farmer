namespace CoFarmer.Entities;

public enum CropType
{
    PepayaCalifornia,
    KakaoMerah,
    Padi
}

public enum ScanMode
{
    DiseaseDetection,
    MeterOcr,
    NutrientAbsorption
}

public enum SourceChannel
{
    WebUi,
    Telegram
}

public enum ScheduleCategory
{
    Harvest,
    Spraying,
    Fertilizing,
    Maintenance
}