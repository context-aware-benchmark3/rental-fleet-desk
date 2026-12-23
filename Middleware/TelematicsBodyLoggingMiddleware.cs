namespace RentalFleetDesk.Middleware;

public class TelematicsBodyLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TelematicsBodyLoggingMiddleware> _logger;

    public TelematicsBodyLoggingMiddleware(RequestDelegate next, ILogger<TelematicsBodyLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Request.EnableBuffering();
        using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        context.Request.Body.Position = 0;
        _logger.LogInformation("Telematics request {Path} body={Body}", context.Request.Path, body);
        await _next(context);
    }
}
