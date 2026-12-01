using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZhunanChurch.Api.DTOs;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Controllers;

[ApiController]
[Route("api/admin/testimonies")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminTestimoniesController(ITestimonyService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<TestimonyDto>>> GetAll([FromQuery] TestimonyQueryParameters query, CancellationToken cancellationToken) => Ok(await service.GetAdminAsync(query, cancellationToken));

    [HttpGet("statistics")]
    public async Task<ActionResult<TestimonyStatisticsDto>> GetStatistics(CancellationToken cancellationToken) => Ok(await service.GetStatisticsAsync(cancellationToken));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<TestimonyDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var testimony = await service.GetAdminByIdAsync(id, cancellationToken);
        return testimony is null ? NotFound() : Ok(testimony);
    }

    [HttpPost]
    public async Task<ActionResult<TestimonyDto>> Create([FromBody] CreateTestimonyRequest request, CancellationToken cancellationToken)
    {
        try { var testimony = await service.CreateAsync(request, cancellationToken); return CreatedAtAction(nameof(GetById), new { id = testimony.Id }, testimony); }
        catch (FeaturedLimitExceededException exception) { return Conflict(new { message = exception.Message }); }
        catch (DbUpdateException) { return BadRequest(new { message = "資料不符合資料庫規則。" }); }
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<TestimonyDto>> Update(long id, [FromBody] UpdateTestimonyRequest request, CancellationToken cancellationToken)
    {
        try { var testimony = await service.UpdateAsync(id, request, cancellationToken); return testimony is null ? NotFound() : Ok(testimony); }
        catch (FeaturedLimitExceededException exception) { return Conflict(new { message = exception.Message }); }
        catch (DbUpdateException) { return BadRequest(new { message = "資料不符合資料庫規則。" }); }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        try { return await service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound(); }
        catch (DbUpdateException) { return BadRequest(new { message = "資料無法刪除。" }); }
    }

    [HttpPost("bulk-delete")]
    public async Task<ActionResult<BulkDeleteTestimoniesResponse>> BulkDelete([FromBody] BulkDeleteTestimoniesRequest request, CancellationToken cancellationToken)
    {
        var result = await service.BulkDeleteAsync(request, cancellationToken);
        return result is null ? NotFound(new { message = "部分文章不存在，未刪除任何資料。" }) : Ok(result);
    }
}
