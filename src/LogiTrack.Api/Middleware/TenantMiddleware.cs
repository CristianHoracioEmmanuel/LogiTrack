namespace LogiTrack.Api.Middleware;
using System.Security.Claims;
using LogiTrack.Application.Contracts;
using Serilog.Context;

public sealed class TenantMiddleware
{
    private const string TenantIdHeader = "X-Tenant-Id";
    private static readonly HashSet<string> ExcludedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/health", "/health/live", "/health/ready", "/hangfire", "/swagger",
        "/api/v1/auth/login", "/api/v1/auth/refresh", "/api/v1/platform/tenants"
    };
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantMiddleware> _logger;
    public TenantMiddleware(RequestDelegate next, ILogger<TenantMiddleware> logger) { _next = next; _logger = logger; }

    public async Task InvokeAsync(HttpContext context, ICurrentTenant currentTenant)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (IsExcluded(path)) { await _next(context); return; }
        var tenantId = ResolveTenantId(context);
        if (tenantId.HasValue)
        {
            currentTenant.SetTenant(tenantId.Value, tenantId.Value.ToString());
            using (LogContext.PushProperty("TenantId", tenantId.Value))
                await _next(context);
        }
        else await _next(context);
    }

    private static Guid? ResolveTenantId(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var claim = context.User.FindFirst("tenant_id") ?? context.User.FindFirst("tid");
            if (claim is not null && Guid.TryParse(claim.Value, out var jwtId)) return jwtId;
        }
        if (context.Request.Headers.TryGetValue(TenantIdHeader, out var h) && Guid.TryParse(h, out var headerId)) return headerId;
        return null;
    }

    private static bool IsExcluded(string path) => ExcludedPaths.Any(e =>
        path.Equals(e, StringComparison.OrdinalIgnoreCase) || path.StartsWith(e + "/", StringComparison.OrdinalIgnoreCase));
}
