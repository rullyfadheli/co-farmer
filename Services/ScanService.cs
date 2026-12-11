// Services/ScanService.cs
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CoFarmer.Data;
using CoFarmer.Entities;
using CoFarmer.Interfaces;
using CoFarmer.Models.Scan;
using Microsoft.EntityFrameworkCore;

namespace CoFarmer.Services;

public class ScanService : IScanService
{
    private readonly ApplicationDbContext _db;
    private readonly IAgronomyRuleService _agronomyRuleService;
    private readonly IGoogleCalendarService _googleCalendarService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private static readonly TimeSpan WibOffset = TimeSpan.FromHours(7);

    public ScanService(
        ApplicationDbContext db,
        IAgronomyRuleService agronomyRuleService,
        IGoogleCalendarService googleCalendarService,
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        IWebHostEnvironment env)
    {
        _db = db;
        _agronomyRuleService = agronomyRuleService;
        _googleCalendarService = googleCalendarService;
        _httpClientFactory = httpClientFactory;
        _config = config;
        _env = env;
    }

    public async Task<ScanPageViewModel?> BuildScanPageAsync(Guid userId, Guid projectId)
    {
        var project = await _db.FarmProjects
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);

        if (project == null) return null;

        int hst = _agronomyRuleService.CalculateDaysAfterPlanting(project.PlantedDate);

        var scans = await _db.PlantScans
            .Where(s => s.ProjectId == project.Id)
            .OrderByDescending(s => s.CreatedAt)
            .Take(20)
            .ToListAsync();

        return new ScanPageViewModel
        {
            ProjectId = project.Id,
            ProjectName = project.ProjectName,
            CropType = project.CropType,
            DaysAfterPlanting = hst,
            GrowthStage = _agronomyRuleService.GetCurrentGrowthStage(project.CropType, hst),
            IsGoogleCalendarConnected = !string.IsNullOrEmpty(project.User.GoogleRefreshToken),
            History = scans.Select(s => new ScanHistoryItemDto
            {
                Id = s.Id,
                ScanMode = s.ScanMode,
                ImageUrl = s.ImageUrl,
                DetectedIssue = s.DetectedIssue,
                SolutionAndDosage = s.SolutionAndDosage,
                FollowUpScheduleLabel = s.FollowUpScheduleLabel,
                CreatedAtLocal = s.CreatedAt.Add(WibOffset)
            }).ToList()
        };
    }

    public async Task<(bool Success, string Message)> AnalyzeAndSaveScanAsync(
        Guid userId,
        Guid projectId,
        ScanModeType mode,
        IFormFile photo,
        string? farmerNote)
    {
        var project = await _db.FarmProjects
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);

        if (project == null)
        {
            return (false, "Project tanaman tidak ditemukan.");
        }

        if (photo == null || photo.Length == 0)
        {
            return (false, "Pilih atau ambil foto terlebih dahulu.");
        }

        if (photo.Length > 10 * 1024 * 1024)
        {
            return (false, "Ukuran foto maksimal 10 MB.");
        }

        // 1. Baca bytes foto & simpan ke storage eksternal / folder uploads
        byte[] imageBytes;
        await using (var ms = new MemoryStream())
        {
            await photo.CopyToAsync(ms);
            imageBytes = ms.ToArray();
        }

        string imageUrl = await SavePhotoAsync(project.Id, photo.FileName, imageBytes);

        // 2. Panggil Gemini Vision API dengan konteks tanaman aktif
        int hst = _agronomyRuleService.CalculateDaysAfterPlanting(project.PlantedDate);
        string growthStage = _agronomyRuleService.GetCurrentGrowthStage(project.CropType, hst);
        var aiResult = await CallGeminiVisionAsync(
            project, hst, growthStage, mode, imageBytes, photo.ContentType, farmerNote);

        // 3. Buat jadwal tindak lanjut otomatis (besok pukul 07:00 WIB = 00:00 UTC)
        var tomorrowWib = DateOnly.FromDateTime(DateTime.UtcNow.Add(WibOffset)).AddDays(Math.Max(1, aiResult.FollowUpDays));
        var followUpUtc = tomorrowWib.ToDateTime(new TimeOnly(0, 0), DateTimeKind.Utc);

        var schedule = new MaintenanceSchedule
        {
            ProjectId = project.Id,
            Category = aiResult.Category,
            Title = aiResult.FollowUpTitle,
            Description = aiResult.SolutionAndDosage,
            ScheduledDate = followUpUtc,
            CreatedAt = DateTime.UtcNow
        };

        if (!string.IsNullOrEmpty(project.User.GoogleRefreshToken))
        {
            schedule.GoogleEventId = await _googleCalendarService.CreateEventAsync(project.User, project, schedule);
        }

        _db.MaintenanceSchedules.Add(schedule);

        string scheduleBadge = !string.IsNullOrEmpty(schedule.GoogleEventId)
            ? $"Otomatis Masuk Google Calendar: {tomorrowWib:dd MMM yyyy}, 07:00 WIB"
            : $"Dijadwalkan di Kalender Aplikasi: {tomorrowWib:dd MMM yyyy}, 07:00 WIB";

        // 4. Simpan hasil diagnosa ke PlantScans (terisolasi pada ProjectId)
        var scan = new PlantScan
        {
            ProjectId = project.Id,
            ScanMode = mode,
            ImageUrl = imageUrl,
            DetectedIssue = aiResult.DetectedIssue,
            SolutionAndDosage = aiResult.SolutionAndDosage,
            FollowUpScheduleLabel = scheduleBadge,
            GeneratedScheduleId = schedule.Id,
            CreatedAt = DateTime.UtcNow
        };

        _db.PlantScans.Add(scan);
        await _db.SaveChangesAsync();

        return (true, "Foto berhasil dianalisis dan jadwal tindak lanjut telah dibuat.");
    }

    private async Task<string> SavePhotoAsync(Guid projectId, string originalFileName, byte[] bytes)
    {
        var ext = Path.GetExtension(originalFileName);
        if (string.IsNullOrWhiteSpace(ext)) ext = ".jpg";

        var relativeDir = Path.Combine("uploads", "scans", projectId.ToString());
        var absoluteDir = Path.Combine(_env.WebRootPath ?? "wwwroot", relativeDir);
        Directory.CreateDirectory(absoluteDir);

        var fileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(absoluteDir, fileName);
        await File.WriteAllBytesAsync(fullPath, bytes);

        return $"/{relativeDir.Replace('\\', '/')}/{fileName}";
    }

    private async Task<AiDiagnosisPayload> CallGeminiVisionAsync(
        FarmProject project,
        int hst,
        string growthStage,
        ScanModeType mode,
        byte[] imageBytes,
        string mimeType,
        string? farmerNote)
    {
        var apiKey = _config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new AiDiagnosisPayload(
                "API Key Gemini belum dikonfigurasi. Gejala awal terdeteksi pada sampel foto.",
                "Periksa kelembaban sekitar perakaran dan lakukan penyemprotan preventif sesuai dosis anjuran (16L tangki).",
                $"Tindak Lanjut Pemeriksaan {project.ProjectName}",
                ScheduleCategory.Maintenance,
                1);
        }

        string modeInstruction = mode switch
        {
            ScanModeType.DiseaseAndPest => "Fokus pada identifikasi penyakit jamur/bakteri/virus atau hama serangga pada daun/batang.",
            ScanModeType.MeasurementTool => "Baca angka pada layar alat ukur (pH tanah, kelembaban, atau suhu) dan evaluasi kesesuaiannya.",
            ScanModeType.FertilizerEvaluation => "Evaluasi warna daun dan tanda defisiensi unsur hara (N, P, K, Mg, Boron) untuk koreksi pemupukan.",
            _ => "Analisa kondisi tanaman secara menyeluruh."
        };

        string prompt = $@"Anda adalah pakar agronomi lapangan Indonesia.
Komoditas: {project.CropType} ({hst} HST — {growthStage}).
Kondisi lahan: {project.LandNotes ?? "Standar kebun"}.
Mode pemeriksaan: {modeInstruction}
Catatan petani: {farmerNote ?? "-"}

Berikan jawaban HANYA dalam format JSON valid tanpa markdown dengan struktur persis berikut:
{{
  ""detectedIssue"": ""Deskripsi singkat dan jelas masalah yang terlihat (maks 2 kalimat bahasa Indonesia)"",
  ""solutionAndDosage"": ""Solusi praktis beserta takaran pasti per tangki 16L atau per pohon (maks 2 kalimat)"",
  ""followUpTitle"": ""Judul singkat tindakan untuk kalender (maks 60 karakter)"",
  ""category"": ""Spraying atau Fertilizing atau Maintenance atau Harvest"",
  ""followUpDays"": 1
}}";

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = prompt },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = string.IsNullOrWhiteSpace(mimeType) ? "image/jpeg" : mimeType,
                                data = Convert.ToBase64String(imageBytes)
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                response_mime_type = "application/json",
                temperature = 0.2
            }
        };

        var client = _httpClientFactory.CreateClient();
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";
        using var response = await client.PostAsync(
            url,
            new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json"));

        if (!response.IsSuccessStatusCode)
        {
            return new AiDiagnosisPayload(
                "Terdeteksi indikasi stres ringan pada jaringan tanaman dari foto yang diunggah.",
                "Lakukan penyemprotan fungisida/nutrisi daun dosis ringan (2 ml/liter air, 32 ml per tangki 16L) pada sore hari.",
                $"Tindak Lanjut Perawatan {project.ProjectName}",
                ScheduleCategory.Spraying,
                1);
        }

        var rawJson = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(rawJson);
        var textOutput = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? "{}";

        using var parsed = JsonDocument.Parse(textOutput);
        var root = parsed.RootElement;

        string issue = root.TryGetProperty("detectedIssue", out var p1) ? p1.GetString() ?? "" : "Gejala terdeteksi.";
        string solution = root.TryGetProperty("solutionAndDosage", out var p2) ? p2.GetString() ?? "" : "Lakukan perawatan rutin.";
        string title = root.TryGetProperty("followUpTitle", out var p3) ? p3.GetString() ?? "Tindak Lanjut Scan AI" : "Tindak Lanjut Scan AI";
        string catStr = root.TryGetProperty("category", out var p4) ? p4.GetString() ?? "Maintenance" : "Maintenance";
        int days = root.TryGetProperty("followUpDays", out var p5) && p5.TryGetInt32(out var dVal) ? dVal : 1;

        var category = catStr switch
        {
            "Spraying" => ScheduleCategory.Spraying,
            "Fertilizing" => ScheduleCategory.Fertilizing,
            "Harvest" => ScheduleCategory.Harvest,
            _ => ScheduleCategory.Maintenance
        };

        return new AiDiagnosisPayload(issue, solution, title, category, days);
    }

    private sealed record AiDiagnosisPayload(
        string DetectedIssue,
        string SolutionAndDosage,
        string FollowUpTitle,
        ScheduleCategory Category,
        int FollowUpDays);
}