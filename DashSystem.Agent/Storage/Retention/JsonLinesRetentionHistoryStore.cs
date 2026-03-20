using System.Text.Json;
using DashSystem.Agent.Options;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Storage.Retention;

public sealed class JsonLinesRetentionHistoryStore : IRetentionHistoryStore
{
    private readonly object _gate = new();
    private readonly ILogger<JsonLinesRetentionHistoryStore> _logger;
    private readonly IOptionsMonitor<RetentionOptions> _options;
    private readonly List<RetentionHistoryPoint> _points;

    public JsonLinesRetentionHistoryStore(
        ILogger<JsonLinesRetentionHistoryStore> logger,
        IOptionsMonitor<RetentionOptions> options)
    {
        _logger = logger;
        _options = options;
        _points = LoadFromDisk();
        TrimToRetention();
        PersistAll();
    }

    public IReadOnlyList<RetentionHistoryPoint> GetAll()
    {
        lock (_gate)
        {
            return _points.ToArray();
        }
    }

    public void Append(RetentionHistoryPoint point)
    {
        lock (_gate)
        {
            _points.Add(point);
            TrimToRetention();
            PersistLine(point);
            if (_points.Count % 1000 == 0)
            {
                PersistAll();
            }
        }
    }

    private List<RetentionHistoryPoint> LoadFromDisk()
    {
        var path = GetFullPath(_options.CurrentValue.HistoryFilePath);
        try
        {
            if (!File.Exists(path))
            {
                return new List<RetentionHistoryPoint>();
            }

            var list = new List<RetentionHistoryPoint>();
            foreach (var line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var item = JsonSerializer.Deserialize<RetentionHistoryPoint>(line);
                if (item is not null)
                {
                    list.Add(item);
                }
            }

            return list;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao carregar histórico de retenção em {Path}", path);
            return new List<RetentionHistoryPoint>();
        }
    }

    private void PersistLine(RetentionHistoryPoint point)
    {
        var path = GetFullPath(_options.CurrentValue.HistoryFilePath);
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(point);
            File.AppendAllText(path, json + Environment.NewLine);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao persistir histórico de retenção em {Path}", path);
        }
    }

    private void TrimToRetention()
    {
        var retentionHours = 72;
        var cutoff = DateTimeOffset.UtcNow.AddHours(-retentionHours);
        _points.RemoveAll(p => p.CollectedAtUtc < cutoff);
    }

    private void PersistAll()
    {
        var path = GetFullPath(_options.CurrentValue.HistoryFilePath);
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var lines = _points
                .OrderBy(p => p.CollectedAtUtc)
                .Select(p => JsonSerializer.Serialize(p));

            File.WriteAllLines(path, lines);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao compactar histórico de retenção em {Path}", path);
        }
    }

    private static string GetFullPath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
        {
            return configuredPath;
        }

        return Path.Combine(AppContext.BaseDirectory, configuredPath);
    }
}
