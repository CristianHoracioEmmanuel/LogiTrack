namespace LogiTrack.Application.Features.Customers.Queries;
using LogiTrack.Application.Contracts;
using LogiTrack.SharedKernel.Common;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

public sealed record GetCustomersQuery(PaginationParams Pagination, bool? IsActive = null) : IRequest<PagedList<CustomerSummaryDto>>;
public sealed record CustomerSummaryDto(Guid Id, string Code, string Name, string ContactEmail, string? ContactPhone, bool IsActive, DateTime CreatedAt);
public sealed record GetCustomerByIdQuery(Guid CustomerId) : IRequest<CustomerDetailDto>;
public sealed record CustomerDetailDto(Guid Id, string Code, string Name, string ContactEmail, string? ContactName, string? ContactPhone, string? TaxId, bool IsActive, string? Notes, DateTime CreatedAt);

public sealed class GetCustomersQueryHandler : IRequestHandler<GetCustomersQuery, PagedList<CustomerSummaryDto>>
{
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public GetCustomersQueryHandler(IQueryDbContext db, ICurrentTenant t) { _db = db; _tenant = t; }
    public async Task<PagedList<CustomerSummaryDto>> Handle(GetCustomersQuery request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var query = _db.Customers.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (request.IsActive.HasValue) query = query.Where(c => c.IsActive == request.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(request.Pagination.SearchTerm)) { var t = request.Pagination.SearchTerm.ToLower(); query = query.Where(c => c.Name.ToLower().Contains(t) || c.Code.ToLower().Contains(t)); }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.Name).Skip(request.Pagination.Skip).Take(request.Pagination.Take)
            .Select(c => new CustomerSummaryDto(c.Id, c.Code, c.Name, c.ContactEmail, c.ContactPhone, c.IsActive, c.CreatedAt)).ToListAsync(ct);
        return PagedList<CustomerSummaryDto>.Create(items, total, request.Pagination);
    }
}

public sealed class GetCustomerByIdQueryHandler : IRequestHandler<GetCustomerByIdQuery, CustomerDetailDto>
{
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public GetCustomerByIdQueryHandler(IQueryDbContext db, ICurrentTenant t) { _db = db; _tenant = t; }
    public async Task<CustomerDetailDto> Handle(GetCustomerByIdQuery request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var c = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CustomerId && c.TenantId == tenantId, ct) ?? throw new NotFoundException("Customer", request.CustomerId);
        return new CustomerDetailDto(c.Id, c.Code, c.Name, c.ContactEmail, c.ContactName, c.ContactPhone, c.TaxId, c.IsActive, c.Notes, c.CreatedAt);
    }
}
