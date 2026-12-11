using CoFarmer.Entities;
using CoFarmer.Models.Project;

namespace CoFarmer.Interfaces;

public interface IProjectContextService
{
    Task<FarmProject?> GetActiveProjectAsync(Guid userId, HttpRequest request);
    Task<ProjectSwitcherViewModel> GetSwitcherViewModelAsync(Guid userId, HttpRequest request);
}