namespace DashSystem.Agent.Models.Retention;

public enum RetentionTrend
{
    Stable = 0,
    Up = 1,
    Down = 2
}

public enum RetentionAlertLevel
{
    Info = 0,
    Warning = 1,
    Critical = 2
}

public sealed record RetentionAlert(
    RetentionAlertLevel Level,
    string Message
);

public sealed record RetentionHistoryItem(
    DateTimeOffset CollectedAtUtc,
    long FolderBytes,
    double RetentionHours,
    double ConsumptionGbPerHour
);

public sealed record RetentionSourceSnapshot(
    string SourceName,
    string SourcePath,
    string DriveName,
    double RetentionHours,
    double RetentionDays,
    double ConsumptionGbPerHour,
    double EstimatedRemainingRetentionHours,
    RetentionTrend Trend,
    int ExpectedRetentionHours,
    IReadOnlyList<RetentionAlert> Alerts,
    IReadOnlyList<RetentionHistoryItem> History
);

public sealed record RetentionSnapshotResponse(
    DateTimeOffset SnapshotAtUtc,
    bool IsStale,
    string? Error,
    IReadOnlyList<RetentionSourceSnapshot> Sources
);
