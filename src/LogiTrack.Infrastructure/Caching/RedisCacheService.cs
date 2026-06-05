namespace LogiTrack.Infrastructure.Caching;
using System.Text.Json;
using LogiTrack.Application.Contracts;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

public sealed class RedisCacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private static readonly TimeSpan DefaultExpiry = TimeSpan.FromMinutes(60);
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IDistributedCache cache, ILogger<RedisCacheService> logger) { _cache = cache; _logger = logger; }

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class
    {
        try { var bytes = await _cache.GetAsync(key, ct); return bytes is null ? null : JsonSerializer.Deserialize<T>(bytes, JsonOpts); }
        catch (Exception ex) { _logger.LogWarning(ex, "Cache GET failed for key {Key}", key); return null; }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default) where T : class
    {
        try { var bytes = JsonSerializer.SerializeToUtf8Bytes(value, JsonOpts); await _cache.SetAsync(key, bytes, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiry ?? DefaultExpiry }, ct); }
        catch (Exception ex) { _logger.LogWarning(ex, "Cache SET failed for key {Key}", key); }
    }

    public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiry = null, CancellationToken ct = default) where T : class
    {
        var cached = await GetAsync<T>(key, ct);
        if (cached is not null) return cached;
        var value = await factory();
        await SetAsync(key, value, expiry, ct);
        return value;
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    { try { await _cache.RemoveAsync(key, ct); } catch (Exception ex) { _logger.LogWarning(ex, "Cache REMOVE failed for key {Key}", key); } }

    public Task RemoveByPatternAsync(string pattern, CancellationToken ct = default) { _logger.LogDebug("RemoveByPattern: {Pattern}", pattern); return Task.CompletedTask; }
    public async Task<bool> ExistsAsync(string key, CancellationToken ct = default) { var v = await _cache.GetAsync(key, ct); return v is not null; }
}
