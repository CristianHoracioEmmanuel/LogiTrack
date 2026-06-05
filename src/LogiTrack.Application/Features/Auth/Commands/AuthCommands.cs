namespace LogiTrack.Application.Features.Auth.Commands;
using LogiTrack.Application.Contracts;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

public sealed record LoginCommand(string Email, string Password) : IRequest<LoginResult>;
public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<LoginResult>;
public sealed record RevokeTokenCommand(string RefreshToken) : IRequest;
public sealed record LoginResult(string AccessToken, string RefreshToken, DateTime ExpiresAt, UserInfo User);
public sealed record UserInfo(Guid UserId, string Email, string FullName, Guid TenantId, IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResult>
{
    private readonly IUserRepository _users;
    private readonly IJwtTokenService _jwt;
    private readonly IRefreshTokenService _refresh;
    private readonly ILogger<LoginCommandHandler> _logger;
    public LoginCommandHandler(IUserRepository users, IJwtTokenService jwt, IRefreshTokenService refresh, ILogger<LoginCommandHandler> logger)
    { _users = users; _jwt = jwt; _refresh = refresh; _logger = logger; }

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken ct)
    {
        const string invalid = "Invalid email or password.";
        var user = await _users.GetByEmailAsync(request.Email.ToLower(), ct);
        if (user is null) { await Task.Delay(100, ct); throw new DomainException("Auth.InvalidCredentials", invalid); }
        if (!user.VerifyPassword(request.Password)) throw new DomainException("Auth.InvalidCredentials", invalid);
        if (!user.IsActive) throw new DomainException("Auth.UserInactive", "Account deactivated.");
        var perms = user.GetEffectivePermissions().ToList();
        var roles = user.Roles.Select(r => r.Name).ToList();
        var (token, exp) = _jwt.GenerateAccessToken(user, roles, perms);
        var refresh = await _refresh.CreateAsync(user.Id, ct);
        await _users.SaveChangesAsync(ct);
        return new LoginResult(token, refresh, exp, new UserInfo(user.Id, user.Email, user.FullName, user.TenantId, roles, perms));
    }
}

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, LoginResult>
{
    private readonly IRefreshTokenService _refresh;
    private readonly IJwtTokenService _jwt;
    private readonly IUserRepository _users;
    public RefreshTokenCommandHandler(IRefreshTokenService refresh, IJwtTokenService jwt, IUserRepository users) { _refresh = refresh; _jwt = jwt; _users = users; }
    public async Task<LoginResult> Handle(RefreshTokenCommand request, CancellationToken ct)
    {
        var userId = await _refresh.ValidateAndRevokeAsync(request.RefreshToken, ct) ?? throw new DomainException("Auth.InvalidRefreshToken", "Invalid or expired.");
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new DomainException("Auth.UserNotFound", "Not found.");
        if (!user.IsActive) throw new DomainException("Auth.UserInactive", "Deactivated.");
        var perms = user.GetEffectivePermissions().ToList();
        var roles = user.Roles.Select(r => r.Name).ToList();
        var (token, exp) = _jwt.GenerateAccessToken(user, roles, perms);
        var newRefresh = await _refresh.CreateAsync(user.Id, ct);
        return new LoginResult(token, newRefresh, exp, new UserInfo(user.Id, user.Email, user.FullName, user.TenantId, roles, perms));
    }
}

public sealed class RevokeTokenCommandHandler : IRequestHandler<RevokeTokenCommand>
{
    private readonly IRefreshTokenService _refresh;
    public RevokeTokenCommandHandler(IRefreshTokenService refresh) => _refresh = refresh;
    public async Task Handle(RevokeTokenCommand request, CancellationToken ct) => await _refresh.ValidateAndRevokeAsync(request.RefreshToken, ct);
}
