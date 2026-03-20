using System.Text.Json;
using DashSystem.Agent.Options;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Storage.DiskHistory;

public sealed class JsonLinesDiskHistoryStore : IDiskHistoryStore
{
    private readonly object _gate = new();
    private readonly ILogger<JsonLinesDiskHistoryStore> _logger;
    private readonly IOptionsMonitor<HistoryOptions> _options;
    private readonly List<DiskHistoryPoint> _points;

    public JsonLinesDiskHistoryStore(
        ILogger<JsonLinesDiskHistoryStore> logger,
        IOptionsMonitor<HistoryOptions> options)
    {
        _logger = logger;
        _options = options;
        _points = LoadFromDisk();
        TrimToRetention();
        PersistAll();
    }

    public IReadOnlyList<DiskHistoryPoint> GetAll()
    {
        lock (_gate)
        {
            return _points.ToArray();
        }
    }

    public void Append(DiskHistoryPoint point)
    {
        lock (_gate)
        {
            _points.Add(point);
            TrimToRetention();
            PersistLine(point);
            if (_points.Count % 2000 == 0)
            {
                PersistAll();
            }
        }
    }

    private List<DiskHistoryPoint> LoadFromDisk()
    {
        var path = GetFullPath(_options.CurrentValue.DiskHistoryFilePath);
        try
        {
            if (!File.Exists(path))
            {
                return new List<DiskHistoryPoint>();
            }

            var list = new List<DiskHistoryPoint>();
            foreach (var line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var item = JsonSerializer.Deserialize<DiskHistoryPoint>(line);
                if (item is not null)
                {
                    list.Add(item);
                }
            }

            return list;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao carregar histórico de disco em {Path}", path);
            return new List<DiskHistoryPoint>();
        }
    }

    private void PersistLine(DiskHistoryPoint point)
    {
        var path = GetFullPath(_options.CurrentValue.DiskHistoryFilePath);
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
            _logger.LogWarning(ex, "Falha ao persistir histórico de disco em {Path}", path);
        }
    }

    private void TrimToRetention()
    {
        var retentionHours = _options.CurrentValue.RetentionHours;
        if (retentionHours <= 0)
        {
            retentionHours = 72;
        }

        var cutoff = DateTimeOffset.UtcNow.AddHours(-retentionHours);
        _points.RemoveAll(p => p.CollectedAtUtc < cutoff);
    }

    private void PersistAll()
    {
        var path = GetFullPath(_options.CurrentValue.DiskHistoryFilePath);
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
            _logger.LogWarning(ex, "Falha ao compactar histórico de disco em {Path}", path);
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
