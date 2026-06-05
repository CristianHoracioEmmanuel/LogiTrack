namespace LogiTrack.Api.Controllers.v1;
using Asp.Versioning;
using LogiTrack.Api.Controllers;
using LogiTrack.Application.Features.Auth.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

[ApiVersion("1.0")]
[EnableRateLimiting("auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly IMediator _mediator;
    public AuthController(IMediator mediator) => _mediator = mediator;

    [HttpPost("login")][AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest r, CancellationToken ct)
        => Ok(await _mediator.Send(new LoginCommand(r.Email, r.Password), ct));

    [HttpPost("refresh")][AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest r, CancellationToken ct)
        => Ok(await _mediator.Send(new RefreshTokenCommand(r.RefreshToken), ct));

    [HttpPost("revoke")][Authorize]
    public async Task<IActionResult> Revoke([FromBody] RefreshTokenRequest r, CancellationToken ct)
    { await _mediator.Send(new RevokeTokenCommand(r.RefreshToken), ct); return NoContent(); }
}
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);
