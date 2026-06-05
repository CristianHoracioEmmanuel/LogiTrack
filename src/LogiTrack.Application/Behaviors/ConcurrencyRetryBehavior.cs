namespace LogiTrack.Application.Behaviors;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public interface IRetryOnConcurrency { }

public sealed class ConcurrencyRetryBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int MaxRetries = 3;
    private static readonly TimeSpan BaseDelay = TimeSpan.FromMilliseconds(50);
    private readonly ILogger<ConcurrencyRetryBehavior<TRequest, TResponse>> _logger;
    public ConcurrencyRetryBehavior(ILogger<ConcurrencyRetryBehavior<TRequest, TResponse>> logger) => _logger = logger;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is not IRetryOnConcurrency) return await next();
        var attempt = 0;
        while (true)
        {
            try { return await next(); }
            catch (DbUpdateConcurrencyException ex) when (attempt < MaxRetries)
            {
                attempt++;
                var delay = BaseDelay * (int)Math.Pow(2, attempt - 1);
                _logger.LogWarning("Concurrency conflict on {Request}, attempt {Attempt}/{Max}. Retrying in {Delay}ms.",
                    typeof(TRequest).Name, attempt, MaxRetries, delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
                foreach (var entry in ex.Entries) await entry.ReloadAsync(ct);
            }
        }
    }
}
