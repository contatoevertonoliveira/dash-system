using DashSystem.Agent.Models.Config;
using DashSystem.Agent.Models.Retention;
using DashSystem.Agent.Options;
using DashSystem.Agent.Storage.Config;
using DashSystem.Agent.Storage.Retention;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Services.Retention;

public sealed class RetentionSnapshotService
{
    private readonly object _gate = new();

    private readonly ILogger<RetentionSnapshotService> _logger;
    private readonly IAppConfigStore _configStore;
    private readonly IRetentionHistoryStore _historyStore;
    private readonly IOptionsMonitor<RetentionOptions> _options;

    private RetentionSnapshotResponse? _latest;

    public RetentionSnapshotService(
        ILogger<RetentionSnapshotService> logger,
        IAppConfigStore configStore,
        IRetentionHistoryStore historyStore,
        IOptionsMonitor<RetentionOptions> options)
    {
        _logger = logger;
        _configStore = configStore;
        _historyStore = historyStore;
        _options = options;
    }

    public RetentionSnapshotResponse? GetLatest()
    {
        lock (_gate)
        {
            return _latest;
        }
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var snapshotAt = DateTimeOffset.UtcNow;
        try
        {
            var cfg = _configStore.Get();
            var sources = cfg.RetentionSources;

            var result = cfg.Mode switch
            {
                DataMode.Test => BuildTestSnapshot(snapshotAt),
                DataMode.Production => await BuildProductionSnapshotAsync(snapshotAt, sources, cancellationToken),
                _ => BuildTestSnapshot(snapshotAt)
            };

            lock (_gate)
            {
                _latest = result;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao atualizar snapshot de retenção");
            var last = GetLatest();
            lock (_gate)
            {
                _latest = last is null
                    ? new RetentionSnapshotResponse(snapshotAt, true, "refresh_failed", Array.Empty<RetentionSourceSnapshot>())
                    : last with { IsStale = true, Error = "refresh_failed", SnapshotAtUtc = snapshotAt };
            }
        }
    }

    private RetentionSnapshotResponse BuildTestSnapshot(DateTimeOffset snapshotAtUtc)
    {
        var now = DateTimeOffset.UtcNow;
        var sources = new[]
        {
            new RetentionSourceSnapshot(
                "Pavimento 16",
                @"D:\CFTV\P16",
                "D:\\",
                96,
                4,
                35.2,
                12,
                RetentionTrend.Down,
                72,
                new[] { new RetentionAlert(RetentionAlertLevel.Warning, "Retenção caiu abaixo de 72 horas") },
                new[]
                {
                    new RetentionHistoryItem(now.AddHours(-3), 0, 120, 30),
                    new RetentionHistoryItem(now.AddHours(-2), 0, 110, 32),
                    new RetentionHistoryItem(now.AddHours(-1), 0, 100, 34),
                    new RetentionHistoryItem(now, 0, 96, 35.2)
                }
            ),
            new RetentionSourceSnapshot(
                "Pavimento 17",
                @"D:\CFTV\P17",
                "D:\\",
                160,
                6.67,
                22.1,
                20,
                RetentionTrend.Stable,
                72,
                Array.Empty<RetentionAlert>(),
                new[]
                {
                    new RetentionHistoryItem(now.AddHours(-3), 0, 158, 21.8),
                    new RetentionHistoryItem(now.AddHours(-2), 0, 159, 22.0),
                    new RetentionHistoryItem(now.AddHours(-1), 0, 160, 22.1),
                    new RetentionHistoryItem(now, 0, 160, 22.1)
                }
            )
        };

        return new RetentionSnapshotResponse(snapshotAtUtc, false, null, sources);
    }

    private async Task<RetentionSnapshotResponse> BuildProductionSnapshotAsync(
        DateTimeOffset snapshotAtUtc,
        IReadOnlyList<RetentionSourceConfig> sources,
        CancellationToken cancellationToken)
    {
        if (sources.Count == 0)
        {
            return new RetentionSnapshotResponse(snapshotAtUtc, true, "no_sources_configured", Array.Empty<RetentionSourceSnapshot>());
        }

        var windowHours = Math.Max(1, _options.CurrentValue.TrendWindowHours);
        var cutoff = DateTimeOffset.UtcNow.AddHours(-windowHours);
        var historyAll = _historyStore.GetAll();

        var list = new List<RetentionSourceSnapshot>();

        foreach (var src in sources)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(src.Name) || string.IsNullOrWhiteSpace(src.Path))
            {
                continue;
            }

            var expected = src.ExpectedRetentionHours <= 0 ? 72 : src.ExpectedRetentionHours;

            long folderBytes = 0;
            string driveName = string.Empty;
            long driveFreeBytes = 0;

            try
            {
                folderBytes = await DirectorySizeAsync(src.Path, cancellationToken);
                var root = Path.GetPathRoot(src.Path) ?? string.Empty;
                driveName = root;
                if (!string.IsNullOrWhiteSpace(root))
                {
                    var di = new DriveInfo(root);
                    if (di.IsReady)
                    {
                        driveFreeBytes = di.TotalFreeSpace;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao calcular tamanho do diretório {Path}", src.Path);
                list.Add(
                    new RetentionSourceSnapshot(
                        src.Name,
                        src.Path,
                        driveName,
                        0,
                        0,
                        0,
                        0,
                        RetentionTrend.Stable,
                        expected,
                        new[] { new RetentionAlert(RetentionAlertLevel.Warning, "Falha ao ler diretório") },
                        Array.Empty<RetentionHistoryItem>()
                    )
                );
                continue;
            }

            _historyStore.Append(new RetentionHistoryPoint(snapshotAtUtc, src.Name, src.Path, driveName, folderBytes, driveFreeBytes));

            var window = historyAll
                .Where(p => string.Equals(p.SourceName, src.Name, StringComparison.OrdinalIgnoreCase))
                .Where(p => p.CollectedAtUtc >= cutoff)
                .OrderBy(p => p.CollectedAtUtc)
                .ToArray();

            var consumptionGbPerHour = Math.Max(0, Math.Round(CalculateConsumptionGbPerHour(window), 3));
            var retentionHours = consumptionGbPerHour <= 0
                ? 0
                : Math.Round(folderBytes / (consumptionGbPerHour * 1024d * 1024d * 1024d), 2);
            var retentionDays = Math.Round(retentionHours / 24d, 2);
            var remainingHours = consumptionGbPerHour <= 0
                ? 0
                : Math.Round(driveFreeBytes / (consumptionGbPerHour * 1024d * 1024d * 1024d), 2);

            var trend = CalculateTrend(window, retentionHours, consumptionGbPerHour);
            var alerts = BuildAlerts(retentionHours, expected, trend);

            var historyItems = Downsample(window, 720)
                .Select(p =>
                {
                    var hConsumption = Math.Max(0, Math.Round(CalculateConsumptionGbPerHour(window.Where(x => x.CollectedAtUtc <= p.CollectedAtUtc).ToArray()), 3));
                    var hRetention = hConsumption <= 0 ? 0 : Math.Round(p.FolderBytes / (hConsumption * 1024d * 1024d * 1024d), 2);
                    return new RetentionHistoryItem(p.CollectedAtUtc, p.FolderBytes, hRetention, hConsumption);
                })
                .ToArray();

            list.Add(
                new RetentionSourceSnapshot(
                    src.Name,
                    src.Path,
                    driveName,
                    retentionHours,
                    retentionDays,
                    consumptionGbPerHour,
                    remainingHours,
                    trend,
                    expected,
                    alerts,
                    historyItems
                )
            );
        }

        return new RetentionSnapshotResponse(snapshotAtUtc, false, null, list.OrderBy(x => x.SourceName, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private static IReadOnlyList<RetentionAlert> BuildAlerts(double retentionHours, int expectedHours, RetentionTrend trend)
    {
        var list = new List<RetentionAlert>();
        if (retentionHours > 0 && retentionHours < expectedHours)
        {
            list.Add(new RetentionAlert(RetentionAlertLevel.Warning, $"Retenção caiu abaixo de {expectedHours} horas"));
        }

        if (trend == RetentionTrend.Down)
        {
            list.Add(new RetentionAlert(RetentionAlertLevel.Info, "Retenção em queda"));
        }

        return list;
    }

    private static RetentionTrend CalculateTrend(IReadOnlyList<RetentionHistoryPoint> window, double currentRetentionHours, double currentConsumptionGbPerHour)
    {
        if (window.Count < 2 || currentRetentionHours <= 0 || currentConsumptionGbPerHour <= 0)
        {
            return RetentionTrend.Stable;
        }

        var prev = window[^2];
        var prevRetention = currentConsumptionGbPerHour <= 0 ? 0 : prev.FolderBytes / (currentConsumptionGbPerHour * 1024d * 1024d * 1024d);
        var diff = currentRetentionHours - prevRetention;

        if (diff > 0.5)
        {
            return RetentionTrend.Up;
        }

        if (diff < -0.5)
        {
            return RetentionTrend.Down;
        }

        return RetentionTrend.Stable;
    }

    private static double CalculateConsumptionGbPerHour(IReadOnlyList<RetentionHistoryPoint> points)
    {
        if (points.Count < 2)
        {
            return 0;
        }

        var ordered = points.OrderBy(p => p.CollectedAtUtc).ToArray();
        var t0 = ordered[0].CollectedAtUtc.ToUnixTimeSeconds();
        var xs = new double[ordered.Length];
        var ys = new double[ordered.Length];

        for (var i = 0; i < ordered.Length; i++)
        {
            xs[i] = ordered[i].CollectedAtUtc.ToUnixTimeSeconds() - t0;
            ys[i] = ordered[i].FolderBytes;
        }

        var n = xs.Length;
        var sumX = xs.Sum();
        var sumY = ys.Sum();
        var sumXX = xs.Select(x => x * x).Sum();
        var sumXY = xs.Zip(ys, (x, y) => x * y).Sum();

        var denom = n * sumXX - sumX * sumX;
        if (Math.Abs(denom) < 1e-9)
        {
            return 0;
        }

        var slopeBytesPerSecond = (n * sumXY - sumX * sumY) / denom;
        var slopeBytesPerHour = slopeBytesPerSecond * 3600;
        var gb = 1024d * 1024d * 1024d;
        var gbPerHour = slopeBytesPerHour / gb;
        return gbPerHour;
    }

    private static IEnumerable<RetentionHistoryPoint> Downsample(IReadOnlyList<RetentionHistoryPoint> points, int maxPoints)
    {
        if (points.Count <= maxPoints)
        {
            return points;
        }

        var step = (int)Math.Ceiling(points.Count / (double)maxPoints);
        return points.Where((_, idx) => idx % step == 0);
    }

    private static async Task<long> DirectorySizeAsync(string path, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(path))
        {
            return 0;
        }

        long total = 0;
        foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var info = new FileInfo(file);
                total += info.Length;
            }
            catch
            {
            }
        }

        return await Task.FromResult(total);
    }
}
