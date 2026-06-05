namespace LogiTrack.Application.Contracts;

public interface IFeatureFlagService
{
    Task<bool> IsEnabledAsync(string flagName, Guid? tenantId = null, CancellationToken ct = default);
    Task<Dictionary<string, bool>> GetAllForTenantAsync(Guid tenantId, CancellationToken ct = default);
}
