namespace LogiTrack.Api.Services;
using System.Security.Claims;
using LogiTrack.Application.Contracts;

internal sealed class CurrentUserService : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    public CurrentUserService(IHttpContextAccessor httpContextAccessor) => _httpContextAccessor = httpContextAccessor;

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public Guid? UserId => Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    public string? Email => User?.FindFirstValue(ClaimTypes.Email);
    public string? FullName => User?.FindFirstValue(ClaimTypes.Name) ?? User?.FindFirstValue("name");
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    public bool IsSystemUser => User?.FindFirstValue("system_user") == "true" || _httpContextAccessor.HttpContext is null;
    public Guid? TenantId => Guid.TryParse(User?.FindFirstValue("tenant_id") ?? User?.FindFirstValue("tid"), out var id) ? id : null;
    public IReadOnlyList<string> Roles => User?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? [];
    public IReadOnlyList<string> Permissions => User?.FindAll("permission").Select(c => c.Value).ToList() ?? [];
    public bool HasPermission(string permission) => Permissions.Contains(permission, StringComparer.OrdinalIgnoreCase) || HasRole("PlatformAdmin") || HasRole("TenantAdmin");
    public bool HasRole(string role) => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
}
