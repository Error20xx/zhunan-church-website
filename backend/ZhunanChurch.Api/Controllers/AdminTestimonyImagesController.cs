using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZhunanChurch.Api.Services;

namespace ZhunanChurch.Api.Controllers;

[ApiController]
[Route("api/admin/testimonies/{id:long}/image")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminTestimonyImagesController(ITestimonyService testimonies, IImageValidationService validator, ISupabaseStorageService storage, ILogger<AdminTestimonyImagesController> logger) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Upload(long id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null) return BadRequest(new { message = "請提供圖片檔案。" });
        var oldPath = await testimonies.GetImagePathAsync(id, cancellationToken);
        if (oldPath is null && !await Exists(id, cancellationToken)) return NotFound();
        var validated = await validator.ValidateAsync(file, cancellationToken);
        var path = $"testimonies/{id}/{Guid.NewGuid():N}.{validated.Extension}";
        try
        {
            await using var stream = file.OpenReadStream();
            await storage.UploadAsync(path, stream, validated.ContentType, cancellationToken);
            var updated = await testimonies.SetImagePathAsync(id, path, cancellationToken);
            if (updated is null) { await Cleanup(path, cancellationToken); return NotFound(); }
            if (storage.IsManagedPath(oldPath, id)) await Cleanup(oldPath!, cancellationToken);
            return Ok(updated);
        }
        catch { await Cleanup(path, cancellationToken); throw; }
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var oldPath = await testimonies.GetImagePathAsync(id, cancellationToken);
        if (oldPath is null) return NotFound();
        if (!storage.IsManagedPath(oldPath, id)) return BadRequest(new { message = "此圖片不是由本系統管理的 Storage 圖片。" });
        var updated = await testimonies.SetImagePathAsync(id, null, cancellationToken);
        if (updated is null) return NotFound();
        try
        {
            await storage.DeleteAsync(oldPath, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Storage image cleanup failed for testimony {TestimonyId}: {Error}", id, ex.Message);
        }
        return NoContent();
    }
    private async Task<bool> Exists(long id, CancellationToken ct) => await testimonies.GetAdminByIdAsync(id, ct) is not null;
    private async Task Cleanup(string path, CancellationToken ct) { try { await storage.DeleteAsync(path, ct); } catch (Exception ex) { logger.LogWarning("圖片清理失敗，path={Path}, error={Error}", path, ex.Message); } }
}
