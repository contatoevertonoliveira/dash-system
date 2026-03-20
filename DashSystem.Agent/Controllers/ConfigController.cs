using DashSystem.Agent.Models.Config;
using DashSystem.Agent.Storage.Config;
using Microsoft.AspNetCore.Mvc;

namespace DashSystem.Agent.Controllers;

[ApiController]
[Route("api/config")]
public sealed class ConfigController : ControllerBase
{
    private readonly IAppConfigStore _store;

    public ConfigController(IAppConfigStore store)
    {
        _store = store;
    }

    [HttpGet]
    [ProducesResponseType(typeof(AppConfig), StatusCodes.Status200OK)]
    public ActionResult<AppConfig> Get()
    {
        return Ok(_store.Get());
    }

    [HttpPut]
    [ProducesResponseType(typeof(AppConfig), StatusCodes.Status200OK)]
    public ActionResult<AppConfig> Put([FromBody] AppConfig config)
    {
        var saved = _store.Save(config);
        return Ok(saved);
    }
}
