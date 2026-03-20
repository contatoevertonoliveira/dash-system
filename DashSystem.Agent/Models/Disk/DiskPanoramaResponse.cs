using DashSystem.Agent.Services.Disk;

namespace DashSystem.Agent.Models.Disk;

public sealed record DiskPanoramaResponse(
    DateTimeOffset CollectedAtUtc,
    string DriveName,
    long TotalBytes,
    long FreeBytes,
    long UsedBytes,
    double FreePercent,
    double UsedPercent,
    DiskAlertLevel AlertLevel,
    double FreeRateGbPerHour,
    double ConsumptionRateGbPerHour,
    DiskTrend Trend
);
