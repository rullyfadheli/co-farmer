// Interfaces/IScanService.cs
using CoFarmer.Entities;
using CoFarmer.Models.Scan;

namespace CoFarmer.Interfaces;

public interface IScanService
{
    Task<ScanPageViewModel?> BuildScanPageAsync(Guid userId, Guid projectId);
    Task<(bool Success, string Message)> AnalyzeAndSaveScanAsync(
        Guid userId,
        Guid projectId,
        ScanModeType mode,
        IFormFile photo,
        string? farmerNote);
}