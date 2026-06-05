namespace LogiTrack.Api.Controllers.v1;
using Asp.Versioning;
using LogiTrack.Api.Controllers;
using LogiTrack.Application.Features.Inventory.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiVersion("1.0")][Authorize]
public sealed class ProductsController : ApiControllerBase
{
    private readonly IMediator _mediator;
    public ProductsController(IMediator mediator) => _mediator = mediator;

    [HttpPost("{id:guid}/stock/adjust")]
    public async Task<IActionResult> AdjustStock(Guid id, [FromBody] AdjustBody b, CancellationToken ct)
        => Ok(await _mediator.Send(new AdjustStockCommand(id, b.WarehouseId, b.Quantity, b.Reason), ct));
}
public sealed record AdjustBody(Guid WarehouseId, decimal Quantity, string Reason);
