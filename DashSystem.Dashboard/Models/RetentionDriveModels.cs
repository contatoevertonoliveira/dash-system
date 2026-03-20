namespace DashSystem.Dashboard.Models;

public sealed record RetentionDriveSnapshot(
    string DriveName,
    double TotalConsumptionGbPerHour,
    double EstimatedRemainingRetentionHours,
    double EstimatedRemainingRetentionDays,
    int ExpectedRetentionHours,
    IReadOnlyList<RetentionAlert> Alerts
);

public sealed record RetentionDrivesResponse(
    DateTimeOffset SnapshotAtUtc,
    bool IsStale,
    string? Error,
    IReadOnlyList<RetentionDriveSnapshot> Drives
);
