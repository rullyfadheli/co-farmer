using CoFarmer.Models.Dashboard;

namespace CoFarmer.Interfaces;

public interface IDashboardService
{
    Task<DashboardViewModel?> BuildDashboardAsync(Guid userId, Guid projectId, int? year = null, int? month = null);
    Task<bool> ToggleScheduleCompleteAsync(Guid userId, Guid projectId, Guid scheduleId);
    Task<bool> CreateManualScheduleAsync(Guid userId, Guid projectId, CreateManualScheduleDto dto);
}