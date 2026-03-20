using DashSystem.Agent.Models.Disk;
using DashSystem.Agent.Options;
using DashSystem.Agent.Services.Disk;
using DashSystem.Agent.Storage;
using DashSystem.Agent.Storage.DiskHistory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Controllers;

[ApiController]
[Route("api/disks")]
public sealed class DisksController : ControllerBase
{
    private readonly IMetricsStore _metricsStore;
    private readonly IDiskHistoryStore _historyStore;
    private readonly IOptionsMonitor<DiskCftvOptions> _diskOptions;

    public DisksController(
        IMetricsStore metricsStore,
        IDiskHistoryStore historyStore,
        IOptionsMonitor<DiskCftvOptions> diskOptions)
    {
        _metricsStore = metricsStore;
        _historyStore = historyStore;
        _diskOptions = diskOptions;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DiskPanoramaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public ActionResult<IReadOnlyList<DiskPanoramaResponse>> Get()
    {
        var metrics = _metricsStore.GetLatest();
        if (metrics is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "metrics_not_ready" });
        }

        var cftvDriveLetter = _diskOptions.CurrentValue.DriveLetter;
        if (string.IsNullOrWhiteSpace(cftvDriveLetter))
        {
            cftvDriveLetter = "D";
        }

        var cutoff = DateTimeOffset.UtcNow.AddHours(-Math.Max(1, _diskOptions.CurrentValue.TrendWindowHours));
        var historyAll = _historyStore.GetAll();

        var list = metrics.Disks
            .Select(d =>
            {
                var driveLetter = d.Name.Length > 0 ? d.Name[0].ToString() : d.Name;
                var history = historyAll
                    .Where(p => p.DriveName.StartsWith(driveLetter, StringComparison.OrdinalIgnoreCase))
                    .Where(p => p.CollectedAtUtc >= cutoff)
                    .ToArray();

                var freeRate = DiskRateCalculator.CalculateFreeRateGbPerHour(history);
                var consumptionRate = Math.Max(0, -freeRate);

                var trend = DiskTrend.Stable;
                if (freeRate > 0.10)
                {
                    trend = DiskTrend.Recovering;
                }
                else if (freeRate < -0.10)
                {
                    trend = DiskTrend.Degrading;
                }

                var alert = DiskAlertLevel.Ok;
                if (d.Name.StartsWith(cftvDriveLetter, StringComparison.OrdinalIgnoreCase))
                {
                    var current = new DiskHistoryPoint(metrics.CollectedAtUtc, d.Name, d.TotalBytes, d.FreeBytes);
                    if (current.FreePercent <= _diskOptions.CurrentValue.CriticalFreePercent)
                    {
                        alert = DiskAlertLevel.Critical;
                    }
                    else if (current.FreePercent <= _diskOptions.CurrentValue.WarningFreePercent)
                    {
                        alert = DiskAlertLevel.Warning;
                    }
                }

                return new DiskPanoramaResponse(
                    metrics.CollectedAtUtc,
                    d.Name,
                    d.TotalBytes,
                    d.FreeBytes,
                    d.UsedBytes,
                    d.TotalBytes <= 0 ? 0 : Math.Round((double)d.FreeBytes / d.TotalBytes * 100, 4),
                    d.UsedPercent,
                    alert,
                    Math.Round(freeRate, 3),
                    Math.Round(consumptionRate, 3),
                    trend
                );
            })
            .OrderBy(x => x.DriveName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return Ok(list);
    }
}
