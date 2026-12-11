using System.Security.Claims;
using CoFarmer.Interfaces;
using CoFarmer.Models.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoFarmer.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IProjectContextService _projectContext;
    private readonly IDashboardService _dashboardService;

    public DashboardController(
        IProjectContextService projectContext,
        IDashboardService dashboardService)
    {
        _projectContext = projectContext;
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year = null, int? month = null)
    {
        var userId = GetCurrentUserId();
        var activeProject = await _projectContext.GetActiveProjectAsync(userId, Request);

        if (activeProject == null)
        {
            return RedirectToAction("Create", "Project");
        }

        var vm = await _dashboardService.BuildDashboardAsync(userId, activeProject.Id, year, month);
        if (vm == null)
        {
            return RedirectToAction("Create", "Project");
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleComplete(Guid scheduleId, int? year = null, int? month = null)
    {
        var userId = GetCurrentUserId();
        var activeProject = await _projectContext.GetActiveProjectAsync(userId, Request);
        if (activeProject == null) return RedirectToAction("Create", "Project");

        await _dashboardService.ToggleScheduleCompleteAsync(userId, activeProject.Id, scheduleId);
        return RedirectToAction(nameof(Index), new { year, month });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddManualSchedule([Bind(Prefix = "NewSchedule")] CreateManualScheduleDto dto)
    {
        var userId = GetCurrentUserId();
        var activeProject = await _projectContext.GetActiveProjectAsync(userId, Request);
        if (activeProject == null) return RedirectToAction("Create", "Project");

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Periksa kembali nama kegiatan dan tanggal jadwal.";
            return RedirectToAction(nameof(Index));
        }

        await _dashboardService.CreateManualScheduleAsync(userId, activeProject.Id, dto);
        TempData["SuccessMessage"] = $"Jadwal \"{dto.Title}\" berhasil ditambahkan.";

        return RedirectToAction(nameof(Index), new
        {
            year = dto.ScheduledDate.Year,
            month = dto.ScheduledDate.Month
        });
    }

    private Guid GetCurrentUserId()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID tidak ditemukan.");
        return Guid.Parse(idClaim);
    }
}