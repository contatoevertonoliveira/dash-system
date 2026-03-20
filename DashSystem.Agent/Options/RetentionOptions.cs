namespace DashSystem.Agent.Options;

public sealed class RetentionOptions
{
    public const string SectionName = "Retention";

    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromHours(1);
    public int TrendWindowHours { get; set; } = 24;
    public string HistoryFilePath { get; set; } = "data/retention-history.jsonl";
}
