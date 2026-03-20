using DashSystem.Agent.Models;
using DashSystem.Agent.Storage;
using Microsoft.AspNetCore.Mvc;

namespace DashSystem.Agent.Controllers;

[ApiController]
[Route("api/metrics")]
public sealed class MetricsController : ControllerBase
{
    private readonly IMetricsStore _store;

    public MetricsController(IMetricsStore store)
    {
        _store = store;
    }

    [HttpGet]
    [ProducesResponseType(typeof(MachineMetrics), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public ActionResult<MachineMetrics> Get()
    {
        var latest = _store.GetLatest();
        if (latest is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "metrics_not_ready" });
        }

        return Ok(latest);
    }
}
