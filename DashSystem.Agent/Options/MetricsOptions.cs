namespace DashSystem.Agent.Options;

public sealed class MetricsOptions
{
    public const string SectionName = "Metrics";

    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromSeconds(60);
}
