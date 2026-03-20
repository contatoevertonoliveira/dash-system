namespace DashSystem.Agent.Storage.Retention;

public sealed record RetentionHistoryPoint(
    DateTimeOffset CollectedAtUtc,
    string SourceName,
    string SourcePath,
    string DriveName,
    long FolderBytes,
    long DriveFreeBytes
);
