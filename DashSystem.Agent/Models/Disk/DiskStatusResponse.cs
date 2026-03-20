using DashSystem.Agent.Services.Disk;

namespace DashSystem.Agent.Models.Disk;

public sealed record DiskStatusResponse(
    DateTimeOffset CollectedAtUtc,
    string DriveName,
    long TotalBytes,
    long FreeBytes,
    long UsedBytes,
    double FreePercent,
    double UsedPercent,
    DiskAlertLevel AlertLevel,
    double RecoveryRateGbPerHour,
    DiskTrend Trend,
    IReadOnlyList<DiskHistoryItem> History
);

public sealed record DiskHistoryItem(
    DateTimeOffset CollectedAtUtc,
    long FreeBytes,
    double FreePercent
);
