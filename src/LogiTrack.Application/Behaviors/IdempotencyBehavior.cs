namespace LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using MediatR;
using Microsoft.Extensions.Logging;

public interface IIdempotentCommand { string? IdempotencyKey { get; } }

public sealed class IdempotencyBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull where TResponse : class
{
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(24);
    private readonly ICacheService _cache;
    private readonly ILogger<IdempotencyBehavior<TRequest, TResponse>> _logger;
    public IdempotencyBehavior(ICacheService cache, ILogger<IdempotencyBehavior<TRequest, TResponse>> logger)
    { _cache = cache; _logger = logger; }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is not IIdempotentCommand cmd || string.IsNullOrWhiteSpace(cmd.IdempotencyKey)) return await next();
        var key = $"idempotency:{typeof(TRequest).Name}:{cmd.IdempotencyKey}";
        var cached = await _cache.GetAsync<TResponse>(key, ct);
        if (cached is not null) { _logger.LogInformation("Idempotency hit: {Key}", cmd.IdempotencyKey); return cached; }
        var response = await next();
        await _cache.SetAsync(key, response, Ttl, ct);
        return response;
    }
}
