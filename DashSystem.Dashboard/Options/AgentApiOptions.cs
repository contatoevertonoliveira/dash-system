namespace DashSystem.Dashboard.Options;

public sealed class AgentApiOptions
{
    public const string SectionName = "AgentApi";

    public string BaseUrl { get; set; } = "http://localhost:5080/";
    public string ApiKey { get; set; } = "dev-key";
}
