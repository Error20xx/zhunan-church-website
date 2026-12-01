using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace ZhunanChurch.Api.Controllers;

[ApiController]
[Route("api/health/database")]
public sealed class DatabaseHealthController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DatabaseHealthController> _logger;

    public DatabaseHealthController(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<DatabaseHealthController> logger)
    {
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var connectionString = _configuration.GetConnectionString("Supabase");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "unavailable",
                message = "資料庫連線設定尚未完成。"
            });
        }

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand("SELECT 1", connection);
            var result = await command.ExecuteScalarAsync(cancellationToken);

            if (result is not 1)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    status = "unavailable",
                    message = "資料庫未回傳預期結果。"
                });
            }

            return Ok(new
            {
                status = "ok",
                message = "資料庫連線正常。"
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "unavailable",
                message = "資料庫連線測試逾時或已取消。"
            });
        }
        catch (NpgsqlException exception)
        {
            _logger.LogWarning("Database health check failed with exception type {ExceptionType}, inner type {InnerExceptionType}, and nested type {NestedExceptionType}.", exception.GetType().Name, exception.InnerException?.GetType().Name ?? "none", exception.InnerException?.InnerException?.GetType().Name ?? "none");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "unavailable",
                message = "目前無法連線至資料庫。"
            });
        }
    }
}
