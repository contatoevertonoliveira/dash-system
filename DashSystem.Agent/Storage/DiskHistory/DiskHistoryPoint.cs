namespace DashSystem.Agent.Storage.DiskHistory;

public sealed record DiskHistoryPoint(
    DateTimeOffset CollectedAtUtc,
    string DriveName,
    long TotalBytes,
    long FreeBytes
)
{
    public long UsedBytes => TotalBytes > FreeBytes ? TotalBytes - FreeBytes : 0;
    public double FreePercent => TotalBytes <= 0 ? 0 : Math.Round((double)FreeBytes / TotalBytes * 100, 4);
    public double UsedPercent => 100 - FreePercent;
}
