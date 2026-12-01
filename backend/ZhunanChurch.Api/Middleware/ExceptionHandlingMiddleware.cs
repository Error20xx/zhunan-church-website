using System.Text.Json;

namespace ZhunanChurch.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            var traceId = context.TraceIdentifier;
            logger.LogError("Unhandled request exception. TraceId={TraceId}, ExceptionType={ExceptionType}", traceId, exception.GetType().Name);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                status = 500,
                message = "伺服器發生未預期錯誤，請稍後再試。",
                traceId
            }));
        }
    }
}
