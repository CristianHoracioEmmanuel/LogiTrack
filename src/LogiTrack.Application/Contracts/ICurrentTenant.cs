namespace LogiTrack.Application.Contracts;

public interface ICurrentTenant
{
    Guid? TenantId { get; }
    string? Identifier { get; }
    bool IsResolved { get; }
    void SetTenant(Guid tenantId, string identifier);
}
