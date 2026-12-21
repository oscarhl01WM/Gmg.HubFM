using Microsoft.AspNetCore.Mvc;

namespace Hub.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HealthStatus>(StatusCodes.Status200OK)]
    public ActionResult<HealthStatus> Get()
    {
        return Ok(new HealthStatus("healthy"));
    }
}

public sealed record HealthStatus(string Status);

