using System.Diagnostics;

namespace RentalFleetDesk.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var watch = Stopwatch.StartNew();
        await _next(context);
        watch.Stop();
        var headers = string.Join("; ", context.Request.Headers.Select(h => $"{h.Key}={h.Value}"));
        _logger.LogInformation("{Method} {Path} {Status} {Elapsed}ms headers={Headers}", context.Request.Method, context.Request.Path, context.Response.StatusCode, watch.ElapsedMilliseconds, headers);
    }
}
