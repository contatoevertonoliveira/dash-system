using DashSystem.Agent.Models.Retention;
using DashSystem.Agent.Services.Retention;
using Microsoft.AspNetCore.Mvc;

namespace DashSystem.Agent.Controllers;

[ApiController]
[Route("api/retention")]
public sealed class RetentionController : ControllerBase
{
    private readonly RetentionSnapshotService _service;

    public RetentionController(RetentionSnapshotService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(RetentionSnapshotResponse), StatusCodes.Status200OK)]
    public ActionResult<RetentionSnapshotResponse> Get()
    {
        var latest = _service.GetLatest();
        if (latest is null)
        {
            return Ok(new RetentionSnapshotResponse(DateTimeOffset.UtcNow, true, "snapshot_not_ready", Array.Empty<RetentionSourceSnapshot>()));
        }

        return Ok(latest);
    }

    [HttpGet("drives")]
    [ProducesResponseType(typeof(RetentionDrivesResponse), StatusCodes.Status200OK)]
    public ActionResult<RetentionDrivesResponse> GetDrives()
    {
        var latest = _service.GetLatest();
        if (latest is null)
        {
            return Ok(new RetentionDrivesResponse(DateTimeOffset.UtcNow, true, "snapshot_not_ready", Array.Empty<RetentionDriveSnapshot>()));
        }

        var drives = latest.Sources
            .Where(s => !string.IsNullOrWhiteSpace(s.DriveName))
            .GroupBy(s => s.DriveName, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var totalConsumption = g.Sum(x => Math.Max(0, x.ConsumptionGbPerHour));

                double driveFreeBytesEstimate = 0;
                foreach (var s in g)
                {
                    if (s.ConsumptionGbPerHour <= 0 || s.EstimatedRemainingRetentionHours <= 0)
                    {
                        continue;
                    }

                    var bytes = s.EstimatedRemainingRetentionHours * s.ConsumptionGbPerHour * 1024d * 1024d * 1024d;
                    if (bytes > driveFreeBytesEstimate)
                    {
                        driveFreeBytesEstimate = bytes;
                    }
                }

                var remainingHours = totalConsumption <= 0
                    ? 0
                    : driveFreeBytesEstimate / (totalConsumption * 1024d * 1024d * 1024d);

                var expected = g
                    .Select(x => x.ExpectedRetentionHours)
                    .Where(x => x > 0)
                    .DefaultIfEmpty(72)
                    .Min();

                var alerts = g.SelectMany(x => x.Alerts).ToList();
                if (remainingHours > 0 && remainingHours < expected)
                {
                    alerts.Add(new RetentionAlert(RetentionAlertLevel.Warning, $"Retenção do disco {g.Key} caiu abaixo de {expected} horas"));
                }

                var uniqueAlerts = alerts
                    .GroupBy(a => $"{a.Level}:{a.Message}", StringComparer.OrdinalIgnoreCase)
                    .Select(x => x.First())
                    .ToArray();

                return new RetentionDriveSnapshot(
                    g.Key,
                    Math.Round(totalConsumption, 3),
                    Math.Round(remainingHours, 2),
                    Math.Round(remainingHours / 24d, 2),
                    expected,
                    uniqueAlerts
                );
            })
            .OrderBy(x => x.DriveName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return Ok(new RetentionDrivesResponse(latest.SnapshotAtUtc, latest.IsStale, latest.Error, drives));
    }
}
