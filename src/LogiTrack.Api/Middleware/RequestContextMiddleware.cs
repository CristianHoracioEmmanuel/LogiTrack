namespace LogiTrack.Api.Middleware;
using Serilog.Context;

public sealed class RequestContextMiddleware
{
    private const string CorrelationIdHeader = "X-Correlation-Id";
    private readonly RequestDelegate _next;
    public RequestContextMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetOrCreateCorrelationId(context);
        context.Items["CorrelationId"] = correlationId;
        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() => { context.Response.Headers.TryAdd(CorrelationIdHeader, correlationId); return Task.CompletedTask; });
        using (LogContext.PushProperty("CorrelationId", correlationId))
            await _next(context);
    }

    private static string GetOrCreateCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationIdHeader, out var existing)
            && !string.IsNullOrWhiteSpace(existing) && Guid.TryParse(existing, out _))
            return existing.ToString()!;
        return Guid.NewGuid().ToString();
    }
}
