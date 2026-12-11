using System.Security.Claims;
using CoFarmer.Data;
using CoFarmer.Entities;
using CoFarmer.Interfaces;
using CoFarmer.Models.Project;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoFarmer.Controllers;

[Authorize]
public class ProjectController : Controller
{
    public const string ActiveProjectCookieName = "CoFarmer.ActiveProjectId";
    private readonly ApplicationDbContext _db;
    private readonly IAgronomyRuleService _agronomyRuleService;

    public ProjectController(ApplicationDbContext db, IAgronomyRuleService agronomyRuleService)
    {
        _db = db;
        _agronomyRuleService = agronomyRuleService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var projects = await _db.FarmProjects
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProjectItemDto
            {
                Id = p.Id,
                ProjectName = p.ProjectName,
                CropType = p.CropType,
                DaysAfterPlanting = Math.Max(0, today.DayNumber - p.PlantedDate.DayNumber)
            })
            .ToListAsync();

        return View(projects);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var userId = GetCurrentUserId();
        var hasProjects = await _db.FarmProjects.AnyAsync(p => p.UserId == userId);

        return View(new CreateProjectDto
        {
            HasExistingProjects = hasProjects,
            PlantedDate = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProjectDto dto)
    {
        var userId = GetCurrentUserId();
        dto.HasExistingProjects = await _db.FarmProjects.AnyAsync(p => p.UserId == userId);

        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var project = new FarmProject
        {
            UserId = userId,
            ProjectName = dto.ProjectName.Trim(),
            CropType = dto.CropType,
            PlantedDate = dto.PlantedDate,
            LandNotes = string.IsNullOrWhiteSpace(dto.LandNotes) ? null : dto.LandNotes.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.FarmProjects.Add(project);

        // Buat jadwal perawatan & estimasi panen awal sesuai jenis tanaman
        var baselineSchedules = _agronomyRuleService.GenerateBaselineSchedules(project);
        if (baselineSchedules.Count > 0)
        {
            _db.MaintenanceSchedules.AddRange(baselineSchedules);
        }

        // Set project aktif di Telegram Bot jika belum terisi
        var user = await _db.Users.FindAsync(userId);
        if (user != null && user.ActiveTelegramProjectId == null)
        {
            user.ActiveTelegramProjectId = project.Id;
        }

        await _db.SaveChangesAsync();

        // Kunci konteks UI ke project yang baru dibuat
        SetActiveProjectCookie(project.Id);

        TempData["SuccessMessage"] = $"Project \"{project.ProjectName}\" berhasil dibuat beserta jadwal dasar.";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Switch(Guid projectId, string? returnUrl = null)
    {
        var userId = GetCurrentUserId();

        var project = await _db.FarmProjects
            .FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);

        if (project == null)
        {
            return NotFound("Project tidak ditemukan.");
        }

        SetActiveProjectCookie(project.Id);

        var user = await _db.Users.FindAsync(userId);
        if (user != null)
        {
            user.ActiveTelegramProjectId = project.Id;
            await _db.SaveChangesAsync();
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    private Guid GetCurrentUserId()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID claim tidak ditemukan.");
        return Guid.Parse(idClaim);
    }

    private void SetActiveProjectCookie(Guid projectId)
    {
        Response.Cookies.Append(ProjectController.ActiveProjectCookieName, projectId.ToString(), new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });
    }
}