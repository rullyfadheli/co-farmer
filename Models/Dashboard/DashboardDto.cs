using System.ComponentModel.DataAnnotations;
using CoFarmer.Entities;

namespace CoFarmer.Models.Dashboard;

public class ScheduleItemDto
{
    public Guid Id { get; set; }
    public ScheduleCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledDateLocal { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsSyncedToGoogle { get; set; }

    public string CategoryLabel => Category switch
    {
        ScheduleCategory.Fertilizing => "Pemupukan",
        ScheduleCategory.Spraying => "Penyemprotan",
        ScheduleCategory.Harvest => "Panen",
        ScheduleCategory.Maintenance => "Maintenance",
        _ => Category.ToString()
    };

    public string BadgeBgClass => Category switch
    {
        ScheduleCategory.Fertilizing => "bg-surface-blue text-on-surface-blue",
        ScheduleCategory.Spraying => "bg-surface-red text-on-surface-red",
        ScheduleCategory.Harvest => "bg-surface-emerald text-on-surface-emerald",
        ScheduleCategory.Maintenance => "bg-surface-amber text-on-surface-amber",
        _ => "bg-surface-muted text-on-surface-variant"
    };

    public string DotColorClass => Category switch
    {
        ScheduleCategory.Fertilizing => "bg-on-surface-blue",
        ScheduleCategory.Spraying => "bg-danger",
        ScheduleCategory.Harvest => "bg-primary",
        ScheduleCategory.Maintenance => "bg-on-surface-amber",
        _ => "bg-on-surface-variant"
    };
}

public class CalendarDayCellDto
{
    public int DayNumber { get; set; }
    public DateOnly Date { get; set; }
    public bool IsToday { get; set; }
    public List<ScheduleItemDto> Schedules { get; set; } = new();
}

public class CreateManualScheduleDto
{
    [Required(ErrorMessage = "Nama kegiatan wajib diisi.")]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public ScheduleCategory Category { get; set; } = ScheduleCategory.Maintenance;

    [Required(ErrorMessage = "Tanggal wajib diisi.")]
    [DataType(DataType.Date)]
    public DateOnly ScheduledDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Time)]
    public TimeOnly ScheduledTime { get; set; } = new(7, 0);

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class DashboardViewModel
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public CropType CropType { get; set; }
    public DateOnly PlantedDate { get; set; }
    public int DaysAfterPlanting { get; set; }
    public string GrowthStage { get; set; } = string.Empty;
    public DateOnly EstimatedFirstHarvest { get; set; }
    public bool IsGoogleCalendarConnected { get; set; }

    public int CurrentYear { get; set; }
    public int CurrentMonth { get; set; }
    public string MonthYearLabel { get; set; } = string.Empty;
    public int LeadingEmptyCells { get; set; }

    public List<ScheduleItemDto> TodaySchedules { get; set; } = new();
    public List<CalendarDayCellDto> CalendarDays { get; set; } = new();
    public CreateManualScheduleDto NewSchedule { get; set; } = new();
}