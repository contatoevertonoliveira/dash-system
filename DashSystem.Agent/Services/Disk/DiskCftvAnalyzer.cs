using DashSystem.Agent.Options;
using DashSystem.Agent.Storage.DiskHistory;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Services.Disk;

public sealed class DiskCftvAnalyzer : IDiskCftvAnalyzer
{
    private readonly IOptionsMonitor<DiskCftvOptions> _options;

    public DiskCftvAnalyzer(IOptionsMonitor<DiskCftvOptions> options)
    {
        _options = options;
    }

    public DiskCftvAnalysis Analyze(DiskHistoryPoint current, IReadOnlyList<DiskHistoryPoint> historyWindow)
    {
        var opts = _options.CurrentValue;

        var alert = DiskAlertLevel.Ok;
        if (current.FreePercent <= opts.CriticalFreePercent)
        {
            alert = DiskAlertLevel.Critical;
        }
        else if (current.FreePercent <= opts.WarningFreePercent)
        {
            alert = DiskAlertLevel.Warning;
        }

        var window = TimeSpan.FromHours(Math.Max(1, opts.TrendWindowHours));
        var rateGbPerHour = CalculateSlopeGbPerHour(historyWindow);

        var trend = DiskTrend.Stable;
        if (rateGbPerHour > 0.10)
        {
            trend = DiskTrend.Recovering;
        }
        else if (rateGbPerHour < -0.10)
        {
            trend = DiskTrend.Degrading;
        }

        return new DiskCftvAnalysis(alert, Math.Round(rateGbPerHour, 3), trend, window);
    }

    private static double CalculateSlopeGbPerHour(IReadOnlyList<DiskHistoryPoint> points)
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
            ys[i] = ordered[i].FreeBytes;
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
        return slopeBytesPerHour / gb;
    }
}
