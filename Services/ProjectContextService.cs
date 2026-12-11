using CoFarmer.Controllers;
using CoFarmer.Data;
using CoFarmer.Entities;
using CoFarmer.Interfaces;
using CoFarmer.Models.Project;
using Microsoft.EntityFrameworkCore;

namespace CoFarmer.Services;

public class ProjectContextService : IProjectContextService
{
    private readonly ApplicationDbContext _db;

    public ProjectContextService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<FarmProject?> GetActiveProjectAsync(Guid userId, HttpRequest request)
    {
        var userProjects = await _db.FarmProjects
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        if (userProjects.Count == 0)
        {
            return null;
        }

        if (request.Cookies.TryGetValue(ProjectController.ActiveProjectCookieName, out var cookieVal) &&
            Guid.TryParse(cookieVal, out var activeId))
        {
            var matched = userProjects.FirstOrDefault(p => p.Id == activeId);
            if (matched != null)
            {
                return matched;
            }
        }

        return userProjects.First();
    }

    public async Task<ProjectSwitcherViewModel> GetSwitcherViewModelAsync(Guid userId, HttpRequest request)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var projects = await _db.FarmProjects
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        Guid? activeId = null;
        if (request.Cookies.TryGetValue(ProjectController.ActiveProjectCookieName, out var cookieVal) &&
            Guid.TryParse(cookieVal, out var parsedId))
        {
            activeId = parsedId;
        }

        var items = projects.Select(p => new ProjectItemDto
        {
            Id = p.Id,
            ProjectName = p.ProjectName,
            CropType = p.CropType,
            DaysAfterPlanting = Math.Max(0, today.DayNumber - p.PlantedDate.DayNumber)
        }).ToList();

        var activeItem = (activeId.HasValue ? items.FirstOrDefault(i => i.Id == activeId.Value) : null)
                         ?? items.FirstOrDefault();

        return new ProjectSwitcherViewModel
        {
            ActiveProject = activeItem,
            AllProjects = items
        };
    }
}