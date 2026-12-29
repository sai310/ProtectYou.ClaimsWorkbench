using System.Diagnostics;

namespace ProtectYou.Claims.Api.Middleware;

/// <summary>Logs HTTP method, path, response status, and duration without inspecting request content.</summary>
public sealed class HttpRequestLoggingMiddleware(
    RequestDelegate next,
    ILogger<HttpRequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            var elapsedMilliseconds = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            logger.LogInformation(
                "HTTP {HttpMethod} {Path} responded {StatusCode} in {ElapsedMilliseconds:F3} ms",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                elapsedMilliseconds);
        }
    }
}
