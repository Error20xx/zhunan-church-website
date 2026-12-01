using Microsoft.AspNetCore.Mvc;

namespace ZhunanChurch.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public ActionResult<HealthResponse> Get()
    {
        return Ok(new HealthResponse("ok", "ZhunanChurch.Api", DateTimeOffset.UtcNow));
    }
}

public sealed record HealthResponse(string Status, string Service, DateTimeOffset TimestampUtc);
