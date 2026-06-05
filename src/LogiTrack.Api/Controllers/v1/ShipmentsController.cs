namespace LogiTrack.Api.Controllers.v1;
using Asp.Versioning;
using LogiTrack.Api.Controllers;
using LogiTrack.Application.Features.Shipments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiVersion("1.0")][Authorize]
public sealed class ShipmentsController : ApiControllerBase
{
    private readonly IMediator _mediator;
    public ShipmentsController(IMediator mediator) => _mediator = mediator;

    [HttpGet("by-order/{orderId:guid}")]
    public async Task<IActionResult> GetByOrder(Guid orderId, CancellationToken ct) => Ok(await _mediator.Send(new GetShipmentByOrderQuery(orderId), ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateShipmentCommand cmd, CancellationToken ct)
        => StatusCode(201, await _mediator.Send(cmd, ct));

    [HttpPost("{id:guid}/tracking")]
    public async Task<IActionResult> AddTracking(Guid id, [FromBody] TrackBody b, CancellationToken ct)
    { await _mediator.Send(new AddTrackingEventCommand(id, b.Status, b.Description, b.Location), ct); return NoContent(); }
}
public sealed record TrackBody(string Status, string Description, string? Location);
