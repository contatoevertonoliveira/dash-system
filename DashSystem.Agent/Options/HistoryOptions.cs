namespace DashSystem.Agent.Options;

public sealed class HistoryOptions
{
    public const string SectionName = "History";

    public int RetentionHours { get; set; } = 72;
    public string DiskHistoryFilePath { get; set; } = "data/disk-history.jsonl";
}
