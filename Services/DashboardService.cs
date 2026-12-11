using System.Globalization;
using CoFarmer.Data;
using CoFarmer.Entities;
using CoFarmer.Interfaces;
using CoFarmer.Models.Dashboard;
using Microsoft.EntityFrameworkCore;

namespace CoFarmer.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;
    private readonly IAgronomyRuleService _agronomyRuleService;
    private readonly IServiceProvider _serviceProvider;
    private static readonly TimeSpan WibOffset = TimeSpan.FromHours(7);

    public DashboardService(
        ApplicationDbContext db,
        IAgronomyRuleService agronomyRuleService,
        IServiceProvider serviceProvider)
    {
        _db = db;
        _agronomyRuleService = agronomyRuleService;
        _serviceProvider = serviceProvider;
    }

    public async Task<DashboardViewModel?> BuildDashboardAsync(
        Guid userId, Guid projectId, int? year = null, int? month = null)
    {
        var project = await _db.FarmProjects
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);

        if (project == null)
        {
            return null;
        }

        var nowWib = DateTime.UtcNow.Add(WibOffset);
        var todayWib = DateOnly.FromDateTime(nowWib);

        int targetYear = year is >= 2020 and <= 2100 ? year.Value : todayWib.Year;
        int targetMonth = month is >= 1 and <= 12 ? month.Value : todayWib.Month;

        var firstDayOfMonth = new DateOnly(targetYear, targetMonth, 1);
        int daysInMonth = DateTime.DaysInMonth(targetYear, targetMonth);
        var lastDayOfMonth = new DateOnly(targetYear, targetMonth, daysInMonth);

        // Rentang UTC untuk query bulan berjalan + hari ini
        var queryStartDate = firstDayOfMonth < todayWib ? firstDayOfMonth : todayWib;
        var queryEndDate = lastDayOfMonth > todayWib ? lastDayOfMonth : todayWib;

        var startUtc = DateTime.SpecifyKind(queryStartDate.ToDateTime(TimeOnly.MinValue).Subtract(WibOffset), DateTimeKind.Utc);
        var endUtc = DateTime.SpecifyKind(queryEndDate.AddDays(1).ToDateTime(TimeOnly.MinValue).Subtract(WibOffset), DateTimeKind.Utc);

        var rawSchedules = await _db.MaintenanceSchedules
            .Where(s => s.ProjectId == project.Id && s.ScheduledDate >= startUtc && s.ScheduledDate < endUtc)
            .OrderBy(s => s.ScheduledDate)
            .ToListAsync();

        var scheduleDtos = rawSchedules.Select(s => new ScheduleItemDto
        {
            Id = s.Id,
            Category = s.Category,
            Title = s.Title,
            Description = s.Description,
            ScheduledDateLocal = s.ScheduledDate.Add(WibOffset),
            IsCompleted = s.IsCompleted,
            IsSyncedToGoogle = !string.IsNullOrEmpty(s.GoogleEventId)
        }).ToList();

        var todaySchedules = scheduleDtos
            .Where(s => DateOnly.FromDateTime(s.ScheduledDateLocal) == todayWib)
            .ToList();

        var calendarDays = new List<CalendarDayCellDto>(daysInMonth);
        for (int day = 1; day <= daysInMonth; day++)
        {
            var currentDate = new DateOnly(targetYear, targetMonth, day);
            calendarDays.Add(new CalendarDayCellDto
            {
                DayNumber = day,
                Date = currentDate,
                IsToday = currentDate == todayWib,
                Schedules = scheduleDtos
                    .Where(s => DateOnly.FromDateTime(s.ScheduledDateLocal) == currentDate)
                    .ToList()
            });
        }

        int hst = _agronomyRuleService.CalculateDaysAfterPlanting(project.PlantedDate);
        var cultureId = new CultureInfo("id-ID");

        return new DashboardViewModel
        {
            ProjectId = project.Id,
            ProjectName = project.ProjectName,
            CropType = project.CropType,
            PlantedDate = project.PlantedDate,
            DaysAfterPlanting = hst,
            GrowthStage = _agronomyRuleService.GetCurrentGrowthStage(project.CropType, hst),
            EstimatedFirstHarvest = _agronomyRuleService.EstimateFirstHarvestDate(project.CropType, project.PlantedDate),
            IsGoogleCalendarConnected = !string.IsNullOrEmpty(project.User.GoogleRefreshToken),

            CurrentYear = targetYear,
            CurrentMonth = targetMonth,
            MonthYearLabel = firstDayOfMonth.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", cultureId),
            LeadingEmptyCells = (int)firstDayOfMonth.DayOfWeek, // Sunday = 0 .. Saturday = 6

            TodaySchedules = todaySchedules,
            CalendarDays = calendarDays,
            NewSchedule = new CreateManualScheduleDto
            {
                ScheduledDate = todayWib
            }
        };
    }

    public async Task<bool> ToggleScheduleCompleteAsync(Guid userId, Guid projectId, Guid scheduleId)
    {
        var schedule = await _db.MaintenanceSchedules
            .Include(s => s.FarmProject)
            .ThenInclude(p => p.User)
            .FirstOrDefaultAsync(s =>
                s.Id == scheduleId &&
                s.ProjectId == projectId &&
                s.FarmProject.UserId == userId);

        if (schedule == null)
        {
            return false;
        }

        schedule.IsCompleted = !schedule.IsCompleted;
        schedule.CompletedAt = schedule.IsCompleted ? DateTime.UtcNow : null;

        await _db.SaveChangesAsync();

        // Sinkronisasi status selesai ke Google Calendar jika sudah terhubung
        var calendarService = _serviceProvider.GetService<IGoogleCalendarService>();
        if (calendarService != null &&
            schedule.IsCompleted &&
            !string.IsNullOrEmpty(schedule.GoogleEventId) &&
            !string.IsNullOrEmpty(schedule.FarmProject.User.GoogleRefreshToken))
        {
            await calendarService.MarkEventCompletedAsync(schedule.FarmProject.User, schedule);
        }

        return true;
    }

    public async Task<bool> CreateManualScheduleAsync(Guid userId, Guid projectId, CreateManualScheduleDto dto)
    {
        var project = await _db.FarmProjects
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);

        if (project == null)
        {
            return false;
        }

        var localDateTime = dto.ScheduledDate.ToDateTime(dto.ScheduledTime);
        var utcDateTime = DateTime.SpecifyKind(localDateTime.Subtract(WibOffset), DateTimeKind.Utc);

        var schedule = new MaintenanceSchedule
        {
            ProjectId = project.Id,
            Category = dto.Category,
            Title = dto.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            ScheduledDate = utcDateTime,
            CreatedAt = DateTime.UtcNow
        };

        // Langsung simpan ke Google Calendar jika akun Google user terhubung
        var calendarService = _serviceProvider.GetService<IGoogleCalendarService>();
        if (calendarService != null && !string.IsNullOrEmpty(project.User.GoogleRefreshToken))
        {
            schedule.GoogleEventId = await calendarService.CreateEventAsync(project.User, project, schedule);
        }

        _db.MaintenanceSchedules.Add(schedule);
        await _db.SaveChangesAsync();
        return true;
    }
}