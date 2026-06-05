namespace LogiTrack.Api.Controllers.v1;
using Asp.Versioning;
using LogiTrack.Api.Controllers;
using LogiTrack.Application.Features.Tenants;
using LogiTrack.SharedKernel.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiVersion("1.0")][Authorize(Policy = "PlatformAdmin")]
public sealed class TenantsController : ApiControllerBase
{
    private readonly IMediator _mediator;
    public TenantsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetTenantsQuery(new PaginationParams { PageNumber = page, PageSize = pageSize }), ct));

    [HttpGet("{id:guid}", Name = "GetTenantById")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) => Ok(await _mediator.Send(new GetTenantByIdQuery(id), ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTenantBody b, CancellationToken ct)
    {
        var r = await _mediator.Send(new CreateTenantCommand(b.Name, b.Identifier, b.ContactEmail, b.ContactName, Enum.Parse<Domain.Tenants.TenantPlan>(b.Plan, true)), ct);
        return CreatedAtRoute("GetTenantById", new { id = r.TenantId }, r);
    }

    [HttpPost("{id:guid}/suspend")]
    public async Task<IActionResult> Suspend(Guid id, [FromBody] SuspendBody b, CancellationToken ct)
    { await _mediator.Send(new SuspendTenantCommand(id, b.Reason), ct); return NoContent(); }

    [HttpPost("{id:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    { await _mediator.Send(new ReactivateTenantCommand(id), ct); return NoContent(); }
}
public sealed record CreateTenantBody(string Name, string Identifier, string ContactEmail, string ContactName, string Plan = "Free");
public sealed record SuspendBody(string Reason);
