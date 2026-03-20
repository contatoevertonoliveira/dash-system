using DashSystem.Agent.Storage.DiskHistory;

namespace DashSystem.Agent.Services.Disk;

public static class DiskRateCalculator
{
    public static double CalculateFreeRateGbPerHour(IReadOnlyList<DiskHistoryPoint> points)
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
