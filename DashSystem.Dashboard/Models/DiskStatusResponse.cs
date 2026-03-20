namespace DashSystem.Dashboard.Models;

public enum DiskAlertLevel
{
    Ok = 0,
    Warning = 1,
    Critical = 2
}

public enum DiskTrend
{
    Stable = 0,
    Recovering = 1,
    Degrading = 2
}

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
