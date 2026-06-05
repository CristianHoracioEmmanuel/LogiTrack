namespace LogiTrack.Api.Controllers.v1;
using Asp.Versioning;
using LogiTrack.Api.Controllers;
using LogiTrack.Application.Features.Customers.Commands;
using LogiTrack.Application.Features.Customers.Queries;
using LogiTrack.SharedKernel.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiVersion("1.0")][Authorize]
public sealed class CustomersController : ApiControllerBase
{
    private readonly IMediator _mediator;
    public CustomersController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetCustomersQuery(new PaginationParams { PageNumber = page, PageSize = pageSize, SearchTerm = search }), ct));

    [HttpGet("{id:guid}", Name = "GetCustomerById")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) => Ok(await _mediator.Send(new GetCustomerByIdQuery(id), ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerCommand cmd, CancellationToken ct)
    { var r = await _mediator.Send(cmd, ct); return CreatedAtRoute("GetCustomerById", new { id = r.CustomerId }, r); }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerBody b, CancellationToken ct)
    { await _mediator.Send(new UpdateCustomerCommand(id, b.Name, b.ContactEmail, b.ContactName, b.ContactPhone), ct); return NoContent(); }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    { await _mediator.Send(new ArchiveCustomerCommand(id), ct); return NoContent(); }
}
public sealed record UpdateCustomerBody(string Name, string ContactEmail, string? ContactName, string? ContactPhone);
