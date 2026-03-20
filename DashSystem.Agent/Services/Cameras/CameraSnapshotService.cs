using System.Globalization;
using System.Text.RegularExpressions;
using DashSystem.Agent.Models.Cameras;
using DashSystem.Agent.Models.Config;
using DashSystem.Agent.Storage.Cameras;
using DashSystem.Agent.Storage.Config;
using Microsoft.Data.SqlClient;

namespace DashSystem.Agent.Services.Cameras;

public sealed class CameraSnapshotService
{
    private static readonly Regex SafeIdentifier = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    private readonly ILogger<CameraSnapshotService> _logger;
    private readonly IAppConfigStore _configStore;
    private readonly ICameraSnapshotStore _snapshotStore;

    public CameraSnapshotService(
        ILogger<CameraSnapshotService> logger,
        IAppConfigStore configStore,
        ICameraSnapshotStore snapshotStore)
    {
        _logger = logger;
        _configStore = configStore;
        _snapshotStore = snapshotStore;
    }

    public CamerasResponse? GetLatest() => _snapshotStore.GetLatest();

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var config = _configStore.Get();
        var snapshotAt = DateTimeOffset.UtcNow;

        try
        {
            CamerasResponse snapshot = config.Mode switch
            {
                DataMode.Test => BuildTestSnapshot(snapshotAt),
                DataMode.Production => await BuildProductionSnapshotAsync(config, snapshotAt, cancellationToken),
                _ => BuildTestSnapshot(snapshotAt)
            };

            _snapshotStore.SetLatest(snapshot);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao atualizar snapshot de câmeras");
            var last = _snapshotStore.GetLatest();
            if (last is not null)
            {
                _snapshotStore.SetLatest(last with { IsStale = true, Error = "refresh_failed" });
                return;
            }

            _snapshotStore.SetLatest(new CamerasResponse(snapshotAt, true, "UNKNOWN", "refresh_failed", Array.Empty<CameraItem>()));
        }
    }

    private CamerasResponse BuildTestSnapshot(DateTimeOffset snapshotAtUtc)
    {
        var now = DateTimeOffset.UtcNow;
        var cams = new[]
        {
            new CameraItem("CAM-01", CameraStatus.Online, now.AddSeconds(-10)),
            new CameraItem("CAM-02", CameraStatus.Online, now.AddSeconds(-5)),
            new CameraItem("CAM-03", CameraStatus.Offline, now.AddMinutes(-15)),
            new CameraItem("CAM-04", CameraStatus.Unstable, now.AddMinutes(-2)),
            new CameraItem("CAM-05", CameraStatus.Online, now.AddSeconds(-20))
        };

        return new CamerasResponse(snapshotAtUtc, false, "TESTE", null, cams);
    }

    private async Task<CamerasResponse> BuildProductionSnapshotAsync(AppConfig config, DateTimeOffset snapshotAtUtc, CancellationToken cancellationToken)
    {
        var cs = BuildConnectionString(config.Maxpro);

        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync(cancellationToken);

        var mapping = config.Cameras;
        if (mapping.AutoDiscover || !HasMapping(mapping))
        {
            var discovered = await DiscoverMappingAsync(conn, cancellationToken);
            if (discovered is not null)
            {
                var updated = config with { Cameras = discovered with { AutoDiscover = mapping.AutoDiscover } };
                _configStore.Save(updated);
                mapping = updated.Cameras;
            }
        }

        if (!HasMapping(mapping))
        {
            return new CamerasResponse(snapshotAtUtc, true, "PRODUCAO", "mapping_not_configured", Array.Empty<CameraItem>());
        }

        var items = await QueryCamerasAsync(conn, mapping, cancellationToken);
        return new CamerasResponse(snapshotAtUtc, false, "PRODUCAO", null, items);
    }

    private static bool HasMapping(CameraSchemaMapping mapping)
    {
        return !string.IsNullOrWhiteSpace(mapping.TableName)
               && !string.IsNullOrWhiteSpace(mapping.NameColumn)
               && !string.IsNullOrWhiteSpace(mapping.StatusColumn)
               && !string.IsNullOrWhiteSpace(mapping.LastCommunicationColumn);
    }

    private static string BuildConnectionString(MaxproSqlConfig cfg)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = cfg.Server,
            InitialCatalog = cfg.Database,
            ConnectTimeout = 5,
            Encrypt = true,
            TrustServerCertificate = true
        };

        if (cfg.AuthType == SqlAuthType.Windows)
        {
            builder.IntegratedSecurity = true;
        }
        else
        {
            builder.IntegratedSecurity = false;
            builder.UserID = cfg.Username ?? string.Empty;
            builder.Password = cfg.Password ?? string.Empty;
        }

        return builder.ConnectionString;
    }

    private async Task<IReadOnlyList<CameraItem>> QueryCamerasAsync(SqlConnection conn, CameraSchemaMapping mapping, CancellationToken cancellationToken)
    {
        var schema = string.IsNullOrWhiteSpace(mapping.TableSchema) ? "dbo" : mapping.TableSchema!;
        var table = mapping.TableName!;
        var nameCol = mapping.NameColumn!;
        var statusCol = mapping.StatusColumn!;
        var lastCol = mapping.LastCommunicationColumn!;

        if (!IsSafeIdentifier(schema) || !IsSafeIdentifier(table) || !IsSafeIdentifier(nameCol) || !IsSafeIdentifier(statusCol) || !IsSafeIdentifier(lastCol))
        {
            throw new InvalidOperationException("Mapeamento contém identificadores inválidos.");
        }

        var sql = $"""
                  SELECT
                      [{nameCol}] AS CameraName,
                      [{statusCol}] AS RawStatus,
                      [{lastCol}] AS LastCommunication
                  FROM [{schema}].[{table}]
                  """;

        await using var cmd = new SqlCommand(sql, conn);
        cmd.CommandTimeout = 10;

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        var list = new List<CameraItem>();
        var nowUtc = DateTimeOffset.UtcNow;

        while (await reader.ReadAsync(cancellationToken))
        {
            var name = reader["CameraName"] as string;
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var rawStatus = reader["RawStatus"]?.ToString();
            var lastComm = ReadDateTimeOffset(reader["LastCommunication"]);

            var status = NormalizeStatus(rawStatus, lastComm, nowUtc);
            list.Add(new CameraItem(name.Trim(), status, lastComm));
        }

        return list.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static DateTimeOffset? ReadDateTimeOffset(object? value)
    {
        if (value is null || value is DBNull)
        {
            return null;
        }

        if (value is DateTime dt)
        {
            if (dt.Kind == DateTimeKind.Unspecified)
            {
                return new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Local)).ToUniversalTime();
            }

            return new DateTimeOffset(dt).ToUniversalTime();
        }

        if (DateTimeOffset.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dto))
        {
            return dto.ToUniversalTime();
        }

        return null;
    }

    private static CameraStatus NormalizeStatus(string? raw, DateTimeOffset? lastCommunicationUtc, DateTimeOffset nowUtc)
    {
        if (lastCommunicationUtc is null)
        {
            return CameraStatus.Offline;
        }

        var age = nowUtc - lastCommunicationUtc.Value;
        if (age >= TimeSpan.FromMinutes(5))
        {
            return CameraStatus.Offline;
        }

        if (age >= TimeSpan.FromMinutes(1))
        {
            return CameraStatus.Unstable;
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            return CameraStatus.Unstable;
        }

        var s = raw.Trim().ToUpperInvariant();
        if (s.Contains("ONLINE") || s.Contains("ON LINE"))
        {
            return CameraStatus.Online;
        }

        if (s.Contains("OFFLINE") || s.Contains("OFF LINE") || s.Contains("DISCONNECTED") || s.Contains("DOWN"))
        {
            return CameraStatus.Offline;
        }

        return CameraStatus.Unstable;
    }

    private async Task<CameraSchemaMapping?> DiscoverMappingAsync(SqlConnection conn, CancellationToken cancellationToken)
    {
        const string sql = """
                           SELECT TABLE_SCHEMA, TABLE_NAME, COLUMN_NAME
                           FROM INFORMATION_SCHEMA.COLUMNS
                           """;

        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

        var columns = new List<(string schema, string table, string col)>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var schema = reader["TABLE_SCHEMA"]?.ToString() ?? "";
            var table = reader["TABLE_NAME"]?.ToString() ?? "";
            var col = reader["COLUMN_NAME"]?.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(schema) || string.IsNullOrWhiteSpace(table) || string.IsNullOrWhiteSpace(col))
            {
                continue;
            }

            columns.Add((schema, table, col));
        }

        var groups = columns
            .GroupBy(c => (c.schema, c.table))
            .Select(g => new
            {
                g.Key.schema,
                g.Key.table,
                Columns = g.Select(x => x.col).ToArray()
            })
            .ToArray();

        var best = groups
            .Select(g => new
            {
                g.schema,
                g.table,
                Mapping = ScoreMapping(g.schema, g.table, g.Columns)
            })
            .Where(x => x.Mapping.score > 0)
            .OrderByDescending(x => x.Mapping.score)
            .FirstOrDefault();

        if (best is null)
        {
            _logger.LogWarning("Auto-discovery: não foi possível identificar tabela/colunas de câmeras no SQL.");
            return null;
        }

        _logger.LogInformation(
            "Auto-discovery: tabela={Schema}.{Table} name={NameCol} status={StatusCol} last={LastCol}",
            best.schema,
            best.table,
            best.Mapping.nameCol,
            best.Mapping.statusCol,
            best.Mapping.lastCol
        );

        return new CameraSchemaMapping(
            true,
            best.schema,
            best.table,
            best.Mapping.nameCol,
            best.Mapping.statusCol,
            best.Mapping.lastCol
        );
    }

    private static (int score, string? nameCol, string? statusCol, string? lastCol) ScoreMapping(string schema, string table, string[] cols)
    {
        var score = 0;
        var tableUpper = table.ToUpperInvariant();
        if (tableUpper.Contains("CAM"))
        {
            score += 10;
        }

        if (tableUpper.Contains("DEVICE"))
        {
            score += 5;
        }

        string? nameCol = Pick(cols, "NAME", "CAMERANAME", "CAM_NAME");
        string? statusCol = Pick(cols, "STATUS", "STATE");
        string? lastCol = Pick(cols, "LASTCOMMUNICATION", "LAST_COMMUNICATION", "LASTHEARTBEAT", "LAST_HEARTBEAT", "LASTUPDATE", "LAST_UPDATE");

        if (nameCol is not null)
        {
            score += 20;
        }

        if (statusCol is not null)
        {
            score += 20;
        }

        if (lastCol is not null)
        {
            score += 20;
        }

        if (nameCol is null || statusCol is null || lastCol is null)
        {
            return (0, null, null, null);
        }

        return (score, nameCol, statusCol, lastCol);
    }

    private static string? Pick(string[] cols, params string[] candidatesUpper)
    {
        foreach (var c in candidatesUpper)
        {
            var match = cols.FirstOrDefault(x => string.Equals(x, c, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        var relaxed = cols.FirstOrDefault(x => candidatesUpper.Any(c => x.ToUpperInvariant().Contains(c)));
        return relaxed;
    }

    private static bool IsSafeIdentifier(string value) => SafeIdentifier.IsMatch(value);
}
