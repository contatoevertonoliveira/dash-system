using DashSystem.Agent.Models.Disk;
using DashSystem.Agent.Options;
using DashSystem.Agent.Services.Disk;
using DashSystem.Agent.Storage;
using DashSystem.Agent.Storage.DiskHistory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Controllers;

[ApiController]
[Route("api/disk")]
public sealed class DiskController : ControllerBase
{
    private readonly IMetricsStore _metricsStore;
    private readonly IDiskHistoryStore _historyStore;
    private readonly IDiskCftvAnalyzer _analyzer;
    private readonly IOptionsMonitor<DiskCftvOptions> _diskOptions;

    public DiskController(
        IMetricsStore metricsStore,
        IDiskHistoryStore historyStore,
        IDiskCftvAnalyzer analyzer,
        IOptionsMonitor<DiskCftvOptions> diskOptions)
    {
        _metricsStore = metricsStore;
        _historyStore = historyStore;
        _analyzer = analyzer;
        _diskOptions = diskOptions;
    }

    [HttpGet]
    [ProducesResponseType(typeof(DiskStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public ActionResult<DiskStatusResponse> Get()
    {
        var metrics = _metricsStore.GetLatest();
        if (metrics is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "metrics_not_ready" });
        }

        var driveLetter = _diskOptions.CurrentValue.DriveLetter;
        if (string.IsNullOrWhiteSpace(driveLetter))
        {
            driveLetter = "D";
        }

        var disk = metrics.Disks.FirstOrDefault(d => d.Name.StartsWith(driveLetter, StringComparison.OrdinalIgnoreCase));
        if (disk is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "disk_not_found" });
        }

        var current = new DiskHistoryPoint(metrics.CollectedAtUtc, disk.Name, disk.TotalBytes, disk.FreeBytes);

        var windowHours = Math.Max(1, _diskOptions.CurrentValue.TrendWindowHours);
        var cutoff = DateTimeOffset.UtcNow.AddHours(-windowHours);

        var history = _historyStore
            .GetAll()
            .Where(p => p.DriveName.StartsWith(driveLetter, StringComparison.OrdinalIgnoreCase))
            .Where(p => p.CollectedAtUtc >= cutoff)
            .ToArray();

        var analysis = _analyzer.Analyze(current, history);

        var fullHistory = _historyStore
            .GetAll()
            .Where(p => p.DriveName.StartsWith(driveLetter, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.CollectedAtUtc)
            .ToArray();

        var historyItems = Downsample(fullHistory, 1500)
            .Select(p => new DiskHistoryItem(p.CollectedAtUtc, p.FreeBytes, p.FreePercent))
            .ToArray();

        return Ok(
            new DiskStatusResponse(
                current.CollectedAtUtc,
                current.DriveName,
                current.TotalBytes,
                current.FreeBytes,
                current.UsedBytes,
                current.FreePercent,
                current.UsedPercent,
                analysis.AlertLevel,
                analysis.RecoveryRateGbPerHour,
                analysis.Trend,
                historyItems
            )
        );
    }

    private static IEnumerable<DiskHistoryPoint> Downsample(IReadOnlyList<DiskHistoryPoint> points, int maxPoints)
    {
        if (points.Count <= maxPoints)
        {
            return points;
        }

        var step = (int)Math.Ceiling(points.Count / (double)maxPoints);
        return points.Where((_, idx) => idx % step == 0);
    }
}
