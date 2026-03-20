namespace DashSystem.Agent.Models.Config;

public enum DataMode
{
    Test = 0,
    Production = 1
}

public enum SqlAuthType
{
    Windows = 0,
    Sql = 1
}

public sealed record MaxproSqlConfig(
    string Server,
    string Database,
    SqlAuthType AuthType,
    string? Username,
    string? Password
);

public sealed record CameraSchemaMapping(
    bool AutoDiscover,
    string? TableSchema,
    string? TableName,
    string? NameColumn,
    string? StatusColumn,
    string? LastCommunicationColumn
);

public sealed record RetentionSourceConfig(
    string Name,
    string Path,
    int ExpectedRetentionHours
);

public sealed record AppConfig(
    DataMode Mode,
    MaxproSqlConfig Maxpro,
    CameraSchemaMapping Cameras
)
{
    public IReadOnlyList<RetentionSourceConfig> RetentionSources { get; init; } = Array.Empty<RetentionSourceConfig>();

    public static AppConfig Default =>
        new(
            DataMode.Test,
            new MaxproSqlConfig(@"BR96NVRSERV01\MAXPRO", "TrinityDatabase", SqlAuthType.Windows, null, null),
            new CameraSchemaMapping(true, null, null, null, null, null)
        )
        {
            RetentionSources = Array.Empty<RetentionSourceConfig>()
        };
}
