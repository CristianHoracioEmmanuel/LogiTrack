namespace LogiTrack.Api.Controllers.v1;
using Asp.Versioning;
using LogiTrack.Api.Controllers;
using LogiTrack.Application.Features.Users;
using LogiTrack.SharedKernel.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiVersion("1.0")][Authorize]
public sealed class UsersController : ApiControllerBase
{
    private readonly IMediator _mediator;
    public UsersController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] bool? isActive = null, CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetUsersQuery(new PaginationParams { PageNumber = page, PageSize = pageSize }, isActive), ct));

    [HttpGet("{id:guid}", Name = "GetUserById")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) => Ok(await _mediator.Send(new GetUserByIdQuery(id), ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserCommand cmd, CancellationToken ct)
    { var r = await _mediator.Send(cmd, ct); return CreatedAtRoute("GetUserById", new { id = r.UserId }, r); }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserBody b, CancellationToken ct)
    { await _mediator.Send(new UpdateUserCommand(id, b.FirstName, b.LastName), ct); return NoContent(); }

    [HttpPost("{id:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> AssignRole(Guid id, Guid roleId, CancellationToken ct)
    { await _mediator.Send(new AssignRoleCommand(id, roleId), ct); return NoContent(); }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    { await _mediator.Send(new DeactivateUserCommand(id), ct); return NoContent(); }
}
public sealed record UpdateUserBody(string FirstName, string LastName);
