using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ZhunanChurch.Api.Controllers;

[ApiController]
[Route("api/admin/me")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminMeController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { userId = User.FindFirst("sub")?.Value, isAdmin = true });
}
