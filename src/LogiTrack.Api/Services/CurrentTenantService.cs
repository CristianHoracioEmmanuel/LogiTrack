namespace LogiTrack.Api.Services;
using LogiTrack.Application.Contracts;

internal sealed class CurrentTenantService : ICurrentTenant
{
    private Guid? _tenantId;
    private string? _identifier;
    public Guid? TenantId => _tenantId;
    public string? Identifier => _identifier;
    public bool IsResolved => _tenantId.HasValue;
    public void SetTenant(Guid tenantId, string identifier) { _tenantId = tenantId; _identifier = identifier; }
}
