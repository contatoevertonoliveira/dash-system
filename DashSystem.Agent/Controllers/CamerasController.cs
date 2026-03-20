using DashSystem.Agent.Models.Cameras;
using DashSystem.Agent.Services.Cameras;
using Microsoft.AspNetCore.Mvc;

namespace DashSystem.Agent.Controllers;

[ApiController]
[Route("api/cameras")]
public sealed class CamerasController : ControllerBase
{
    private readonly CameraSnapshotService _service;

    public CamerasController(CameraSnapshotService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(CamerasResponse), StatusCodes.Status200OK)]
    public ActionResult<CamerasResponse> Get()
    {
        var latest = _service.GetLatest();
        if (latest is null)
        {
            return Ok(new CamerasResponse(DateTimeOffset.UtcNow, true, "UNKNOWN", "snapshot_not_ready", Array.Empty<CameraItem>()));
        }

        return Ok(latest);
    }
}
