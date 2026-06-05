namespace LogiTrack.Infrastructure.Services;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.FeatureFlags;
using LogiTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public sealed class FeatureFlagService : IFeatureFlagService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
    private readonly LogiTrackDbContext _db;
    private readonly ICacheService _cache;
    private readonly ILogger<FeatureFlagService> _logger;

    public FeatureFlagService(LogiTrackDbContext db, ICacheService cache, ILogger<FeatureFlagService> logger)
    { _db = db; _cache = cache; _logger = logger; }

    public async Task<bool> IsEnabledAsync(string flagName, Guid? tenantId = null, CancellationToken ct = default)
    {
        var cacheKey = $"feature:{flagName}:{tenantId?.ToString() ?? "global"}";
        var result = await _cache.GetOrCreateAsync(cacheKey, async () =>
        {
            var flags = await _db.Set<FeatureFlag>().Where(f => f.Name == flagName && (f.TenantId == null || f.TenantId == tenantId)).ToListAsync(ct);
            var tenantFlag = tenantId.HasValue ? flags.FirstOrDefault(f => f.TenantId == tenantId) : null;
            if (tenantFlag is not null) return new FeatureFlagResult(tenantFlag.IsEnabled);
            var globalFlag = flags.FirstOrDefault(f => f.TenantId == null);
            return new FeatureFlagResult(globalFlag?.IsEnabled ?? false);
        }, CacheTtl, ct);
        return result?.IsEnabled ?? false;
    }

    public async Task<Dictionary<string, bool>> GetAllForTenantAsync(Guid tenantId, CancellationToken ct = default)
    {
        var flags = await _db.Set<FeatureFlag>().Where(f => f.TenantId == null || f.TenantId == tenantId).ToListAsync(ct);
        return flags.GroupBy(f => f.Name).ToDictionary(g => g.Key, g =>
        {
            var to = g.FirstOrDefault(f => f.TenantId == tenantId);
            var gl = g.FirstOrDefault(f => f.TenantId == null);
            return to?.IsEnabled ?? gl?.IsEnabled ?? false;
        });
    }

    private sealed record FeatureFlagResult(bool IsEnabled);
}
