namespace LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using MediatR;
using Microsoft.Extensions.Logging;

public interface ICacheable
{
    string CacheKey { get; }
    TimeSpan? CacheExpiry { get; }
    bool BypassCache { get; }
}

public sealed class CachingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull where TResponse : class
{
    private readonly ICacheService _cache;
    private readonly ILogger<CachingBehavior<TRequest, TResponse>> _logger;
    public CachingBehavior(ICacheService cache, ILogger<CachingBehavior<TRequest, TResponse>> logger)
    { _cache = cache; _logger = logger; }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is not ICacheable cacheable || cacheable.BypassCache) return await next();
        var cached = await _cache.GetAsync<TResponse>(cacheable.CacheKey, ct);
        if (cached is not null) { _logger.LogDebug("Cache hit: {Key}", cacheable.CacheKey); return cached; }
        var response = await next();
        await _cache.SetAsync(cacheable.CacheKey, response, cacheable.CacheExpiry, ct);
        return response;
    }
}
