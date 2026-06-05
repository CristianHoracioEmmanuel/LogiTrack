namespace LogiTrack.Api.Controllers.v1;
using Asp.Versioning;
using LogiTrack.Api.Controllers;
using LogiTrack.Application.Features.Orders.Commands;
using LogiTrack.Application.Features.Orders.Queries;
using LogiTrack.SharedKernel.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiVersion("1.0")][Authorize]
public sealed class OrdersController : ApiControllerBase
{
    private readonly IMediator _mediator;
    public OrdersController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null, CancellationToken ct = default)
    {
        var s = status is not null ? Enum.Parse<Domain.Orders.OrderStatus>(status, true) : (Domain.Orders.OrderStatus?)null;
        return Ok(await _mediator.Send(new GetOrdersQuery(new PaginationParams { PageNumber = page, PageSize = pageSize }, s), ct));
    }

    [HttpGet("{id:guid}", Name = "GetOrderById")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) => Ok(await _mediator.Send(new GetOrderByIdQuery(id), ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest r, [FromHeader(Name = "X-Idempotency-Key")] string? key, CancellationToken ct)
    {
        var cmd = new CreateOrderCommand(r.CustomerId, r.Items.Select(i => new OrderItemRequest(i.ProductId, i.Quantity)).ToList(),
            r.ShippingAddress is null ? null : new AddressRequest(r.ShippingAddress.Street, r.ShippingAddress.City, r.ShippingAddress.State, r.ShippingAddress.PostalCode, r.ShippingAddress.CountryCode), r.Notes, key);
        var result = await _mediator.Send(cmd, ct);
        return CreatedAtRoute("GetOrderById", new { id = result.OrderId }, result);
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct) => Ok(await _mediator.Send(new ConfirmOrderCommand(id), ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelOrderRequest r, CancellationToken ct) => Ok(await _mediator.Send(new CancelOrderCommand(id, r.Reason), ct));

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest r, CancellationToken ct)
    { await _mediator.Send(new UpdateOrderStatusCommand(id, r.Status), ct); return NoContent(); }
}
public sealed record CreateOrderRequest(Guid CustomerId, List<OrderItemHttp> Items, ShipAddr? ShippingAddress, string? Notes);
public sealed record OrderItemHttp(Guid ProductId, decimal Quantity);
public sealed record ShipAddr(string Street, string City, string State, string PostalCode, string CountryCode);
public sealed record CancelOrderRequest(string Reason);
public sealed record UpdateStatusRequest(string Status);
