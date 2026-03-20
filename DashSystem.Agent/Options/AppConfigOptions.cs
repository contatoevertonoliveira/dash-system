namespace DashSystem.Agent.Options;

public sealed class AppConfigOptions
{
    public const string SectionName = "AppConfig";

    public string FilePath { get; set; } = "data/config.json";
}
