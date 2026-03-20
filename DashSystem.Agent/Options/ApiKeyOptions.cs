namespace DashSystem.Agent.Options;

public sealed class ApiKeyOptions
{
    public const string SectionName = "Security:ApiKey";

    public string Key { get; set; } = "change-me";
}
