namespace LogiTrack.Application.Features.Customers.Commands;
using LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Customers;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;

public sealed record CreateCustomerCommand(string Code, string Name, string ContactEmail, string? ContactName, string? ContactPhone, string? TaxId, string? Notes) : IRequest<CreateCustomerResult>, ITransactional;
public sealed record CreateCustomerResult(Guid CustomerId, string Code, string Name, string ContactEmail);
public sealed record UpdateCustomerCommand(Guid CustomerId, string Name, string ContactEmail, string? ContactName, string? ContactPhone) : IRequest, ITransactional;
public sealed record ArchiveCustomerCommand(Guid CustomerId) : IRequest, ITransactional;

public sealed class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, CreateCustomerResult>
{
    private readonly ICustomerRepository _repo;
    private readonly ICurrentTenant _tenant;
    public CreateCustomerCommandHandler(ICustomerRepository r, ICurrentTenant t) { _repo = r; _tenant = t; }
    public async Task<CreateCustomerResult> Handle(CreateCustomerCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var existing = await _repo.GetByCodeAsync(request.Code.ToUpper(), tenantId, ct);
        if (existing is not null) throw new ConflictException("Customer.CodeTaken", $"Code '{request.Code}' in use.");
        var c = Customer.Create(tenantId, request.Code, request.Name, request.ContactEmail);
        c.Update(request.Name, request.ContactEmail, request.ContactName, request.ContactPhone);
        await _repo.AddAsync(c, ct);
        await _repo.SaveChangesAsync(ct);
        return new CreateCustomerResult(c.Id, c.Code, c.Name, c.ContactEmail);
    }
}

public sealed class UpdateCustomerCommandHandler : IRequestHandler<UpdateCustomerCommand>
{
    private readonly ICustomerRepository _repo;
    private readonly ICurrentTenant _tenant;
    public UpdateCustomerCommandHandler(ICustomerRepository r, ICurrentTenant t) { _repo = r; _tenant = t; }
    public async Task Handle(UpdateCustomerCommand request, CancellationToken ct)
    {
        var c = await _repo.GetByIdAsync(request.CustomerId, ct) ?? throw new NotFoundException("Customer", request.CustomerId);
        if (c.TenantId != _tenant.TenantId) throw new ForbiddenException();
        c.Update(request.Name, request.ContactEmail, request.ContactName, request.ContactPhone);
        _repo.Update(c);
        await _repo.SaveChangesAsync(ct);
    }
}

public sealed class ArchiveCustomerCommandHandler : IRequestHandler<ArchiveCustomerCommand>
{
    private readonly ICustomerRepository _repo;
    private readonly ICurrentTenant _tenant;
    public ArchiveCustomerCommandHandler(ICustomerRepository r, ICurrentTenant t) { _repo = r; _tenant = t; }
    public async Task Handle(ArchiveCustomerCommand request, CancellationToken ct)
    {
        var c = await _repo.GetByIdAsync(request.CustomerId, ct) ?? throw new NotFoundException("Customer", request.CustomerId);
        if (c.TenantId != _tenant.TenantId) throw new ForbiddenException();
        c.Archive();
        _repo.Update(c);
        await _repo.SaveChangesAsync(ct);
    }
}
