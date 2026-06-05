namespace LogiTrack.Infrastructure.Identity;
using LogiTrack.Application.Contracts;
using LogiTrack.Infrastructure.Options;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly IDatabase _redis;
    private readonly JwtOptions _options;
    private const string KeyPrefix = "refresh_token:";

    public RefreshTokenService(IConnectionMultiplexer redis, IOptions<JwtOptions> options)
    { _redis = redis.GetDatabase(); _options = options.Value; }

    public async Task<string> CreateAsync(Guid userId, CancellationToken ct = default)
    {
        var token = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
        await _redis.StringSetAsync($"{KeyPrefix}{token}", userId.ToString(), TimeSpan.FromDays(_options.RefreshTokenExpiryDays));
        return token;
    }

    public async Task<Guid?> ValidateAndRevokeAsync(string token, CancellationToken ct = default)
    {
        var value = await _redis.StringGetDeleteAsync($"{KeyPrefix}{token}");
        if (!value.HasValue || !Guid.TryParse(value, out var userId)) return null;
        return userId;
    }

    public Task RevokeAllAsync(Guid userId, CancellationToken ct = default) => Task.CompletedTask;
}
