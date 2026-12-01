using Microsoft.AspNetCore.Mvc;
using ZhunanChurch.Api.DTOs;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Controllers;

[ApiController]
[Route("api/testimonies")]
public sealed class TestimoniesController(ITestimonyService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<TestimonyDto>>> GetAll(
        [FromQuery] TestimonyQueryParameters query,
        CancellationToken cancellationToken)
    {
        return Ok(await service.GetPublishedAsync(query, cancellationToken));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<TestimonyDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var testimony = await service.GetPublishedByIdAsync(id, cancellationToken);
        return testimony is null ? NotFound() : Ok(testimony);
    }
}
