namespace LogiTrack.Application.Features.Tenants;
using LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Tenants;
using LogiTrack.SharedKernel.Common;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

public interface ITenantRepository
{
    Task<Tenant?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Tenant?> GetByIdentifierAsync(string identifier, CancellationToken ct = default);
    Task AddAsync(Tenant tenant, CancellationToken ct = default);
    void Update(Tenant tenant);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public sealed record CreateTenantCommand(string Name, string Identifier, string ContactEmail, string ContactName, TenantPlan Plan = TenantPlan.Free) : IRequest<CreateTenantResult>, ITransactional;
public sealed record CreateTenantResult(Guid TenantId, string Name, string Identifier);
public sealed record SuspendTenantCommand(Guid TenantId, string Reason) : IRequest, ITransactional;
public sealed record ReactivateTenantCommand(Guid TenantId) : IRequest, ITransactional;
public sealed record UpdateTenantPlanCommand(Guid TenantId, TenantPlan Plan) : IRequest, ITransactional;
public sealed record GetTenantsQuery(PaginationParams Pagination, TenantStatus? Status = null) : IRequest<PagedList<TenantSummaryDto>>;
public sealed record TenantSummaryDto(Guid Id, string Name, string Identifier, string Status, string Plan, DateTime CreatedAt);
public sealed record GetTenantByIdQuery(Guid TenantId) : IRequest<TenantDetailDto>;
public sealed record TenantDetailDto(Guid Id, string Name, string Identifier, string Status, string Plan, string ContactEmail, string ContactName, int MaxUsers, int MaxOrdersPerMonth, DateTime? SuspendedAt, string? SuspensionReason, DateTime CreatedAt);

public sealed class CreateTenantCommandHandler : IRequestHandler<CreateTenantCommand, CreateTenantResult>
{
    private readonly ITenantRepository _repo;
    public CreateTenantCommandHandler(ITenantRepository r) => _repo = r;
    public async Task<CreateTenantResult> Handle(CreateTenantCommand request, CancellationToken ct)
    {
        var existing = await _repo.GetByIdentifierAsync(request.Identifier.ToLower(), ct);
        if (existing is not null) throw new ConflictException("Tenant.IdentifierTaken", $"Identifier '{request.Identifier}' in use.");
        var t = Tenant.Create(request.Name, request.Identifier, request.ContactEmail, request.ContactName, request.Plan);
        await _repo.AddAsync(t, ct);
        await _repo.SaveChangesAsync(ct);
        return new CreateTenantResult(t.Id, t.Name, t.Identifier);
    }
}

public sealed class SuspendTenantCommandHandler : IRequestHandler<SuspendTenantCommand>
{
    private readonly ITenantRepository _repo;
    public SuspendTenantCommandHandler(ITenantRepository r) => _repo = r;
    public async Task Handle(SuspendTenantCommand request, CancellationToken ct)
    {
        var t = await _repo.GetByIdAsync(request.TenantId, ct) ?? throw new NotFoundException("Tenant", request.TenantId);
        t.Suspend(request.Reason); _repo.Update(t); await _repo.SaveChangesAsync(ct);
    }
}

public sealed class ReactivateTenantCommandHandler : IRequestHandler<ReactivateTenantCommand>
{
    private readonly ITenantRepository _repo;
    public ReactivateTenantCommandHandler(ITenantRepository r) => _repo = r;
    public async Task Handle(ReactivateTenantCommand request, CancellationToken ct)
    {
        var t = await _repo.GetByIdAsync(request.TenantId, ct) ?? throw new NotFoundException("Tenant", request.TenantId);
        t.Reactivate(); _repo.Update(t); await _repo.SaveChangesAsync(ct);
    }
}

public sealed class UpdateTenantPlanCommandHandler : IRequestHandler<UpdateTenantPlanCommand>
{
    private readonly ITenantRepository _repo;
    public UpdateTenantPlanCommandHandler(ITenantRepository r) => _repo = r;
    public async Task Handle(UpdateTenantPlanCommand request, CancellationToken ct)
    {
        var t = await _repo.GetByIdAsync(request.TenantId, ct) ?? throw new NotFoundException("Tenant", request.TenantId);
        t.UpdatePlan(request.Plan); _repo.Update(t); await _repo.SaveChangesAsync(ct);
    }
}

public sealed class GetTenantsQueryHandler : IRequestHandler<GetTenantsQuery, PagedList<TenantSummaryDto>>
{
    private readonly IQueryDbContext _db;
    public GetTenantsQueryHandler(IQueryDbContext db) => _db = db;
    public async Task<PagedList<TenantSummaryDto>> Handle(GetTenantsQuery request, CancellationToken ct)
    {
        var query = _db.Tenants.AsNoTracking();
        if (request.Status.HasValue) query = query.Where(t => t.Status == request.Status.Value);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(t => t.CreatedAt).Skip(request.Pagination.Skip).Take(request.Pagination.Take)
            .Select(t => new TenantSummaryDto(t.Id, t.Name, t.Identifier, t.Status.ToString(), t.Plan.ToString(), t.CreatedAt)).ToListAsync(ct);
        return PagedList<TenantSummaryDto>.Create(items, total, request.Pagination);
    }
}

public sealed class GetTenantByIdQueryHandler : IRequestHandler<GetTenantByIdQuery, TenantDetailDto>
{
    private readonly IQueryDbContext _db;
    public GetTenantByIdQueryHandler(IQueryDbContext db) => _db = db;
    public async Task<TenantDetailDto> Handle(GetTenantByIdQuery request, CancellationToken ct)
    {
        var t = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.TenantId, ct) ?? throw new NotFoundException("Tenant", request.TenantId);
        return new TenantDetailDto(t.Id, t.Name, t.Identifier, t.Status.ToString(), t.Plan.ToString(), t.ContactEmail, t.ContactName, t.MaxUsers, t.MaxOrdersPerMonth, t.SuspendedAt, t.SuspensionReason, t.CreatedAt);
    }
}
