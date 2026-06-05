namespace LogiTrack.Application.Features.Users;
using LogiTrack.Application.Behaviors;
using LogiTrack.Application.Contracts;
using LogiTrack.Domain.Identity;
using LogiTrack.SharedKernel.Common;
using LogiTrack.SharedKernel.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

public sealed record CreateUserCommand(string Email, string Password, string FirstName, string LastName, Guid? RoleId = null) : IRequest<CreateUserResult>, ITransactional;
public sealed record CreateUserResult(Guid UserId, string Email, string FullName, List<string> Roles);
public sealed record UpdateUserCommand(Guid UserId, string FirstName, string LastName) : IRequest, ITransactional;
public sealed record AssignRoleCommand(Guid UserId, Guid RoleId) : IRequest, ITransactional;
public sealed record DeactivateUserCommand(Guid UserId) : IRequest, ITransactional;
public sealed record GetUsersQuery(PaginationParams Pagination, bool? IsActive = null) : IRequest<PagedList<UserSummaryDto>>;
public sealed record UserSummaryDto(Guid Id, string Email, string FullName, bool IsActive, bool EmailConfirmed, DateTime? LastLoginAt, List<string> Roles, DateTime CreatedAt);
public sealed record GetUserByIdQuery(Guid UserId) : IRequest<UserDetailDto>;
public sealed record UserDetailDto(Guid Id, string Email, string FirstName, string LastName, string FullName, bool IsActive, bool EmailConfirmed, bool IsLocked, List<string> Roles, List<string> Permissions, DateTime CreatedAt);

public sealed class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, CreateUserResult>
{
    private readonly IUserRepository _users;
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public CreateUserCommandHandler(IUserRepository u, IQueryDbContext db, ICurrentTenant t) { _users = u; _db = db; _tenant = t; }
    public async Task<CreateUserResult> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct) ?? throw new NotFoundException("Tenant", tenantId);
        var count = await _db.Users.CountAsync(u => u.TenantId == tenantId, ct);
        if (count >= tenant.MaxUsers) throw new DomainException("Tenant.UserLimitReached", $"Plan allows max {tenant.MaxUsers} users.");
        if (await _db.Users.AnyAsync(u => u.Email == request.Email.ToLower(), ct)) throw new ConflictException("User.EmailTaken", $"Email '{request.Email}' in use.");
        var hash = BCrypt.Net.BCrypt.HashPassword(request.Password, 12);
        var user = User.Create(tenantId, request.Email, hash, request.FirstName, request.LastName);
        if (request.RoleId.HasValue) { var role = await _db.Roles.Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == request.RoleId.Value, ct) ?? throw new NotFoundException("Role", request.RoleId.Value); user.AssignRole(role); }
        await _users.AddAsync(user, ct);
        await _users.SaveChangesAsync(ct);
        return new CreateUserResult(user.Id, user.Email, user.FullName, user.Roles.Select(r => r.Name).ToList());
    }
}

public sealed class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand>
{
    private readonly IUserRepository _users;
    private readonly ICurrentTenant _tenant;
    public UpdateUserCommandHandler(IUserRepository u, ICurrentTenant t) { _users = u; _tenant = t; }
    public async Task Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(request.UserId, ct) ?? throw new NotFoundException("User", request.UserId);
        if (user.TenantId != _tenant.TenantId) throw new ForbiddenException();
        user.UpdateProfile(request.FirstName, request.LastName);
        await _users.SaveChangesAsync(ct);
    }
}

public sealed class AssignRoleCommandHandler : IRequestHandler<AssignRoleCommand>
{
    private readonly IUserRepository _users;
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public AssignRoleCommandHandler(IUserRepository u, IQueryDbContext db, ICurrentTenant t) { _users = u; _db = db; _tenant = t; }
    public async Task Handle(AssignRoleCommand request, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(request.UserId, ct) ?? throw new NotFoundException("User", request.UserId);
        if (user.TenantId != _tenant.TenantId) throw new ForbiddenException();
        var role = await _db.Roles.Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == request.RoleId, ct) ?? throw new NotFoundException("Role", request.RoleId);
        user.AssignRole(role);
        await _users.SaveChangesAsync(ct);
    }
}

public sealed class DeactivateUserCommandHandler : IRequestHandler<DeactivateUserCommand>
{
    private readonly IUserRepository _users;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _currentUser;
    public DeactivateUserCommandHandler(IUserRepository u, ICurrentTenant t, ICurrentUser cu) { _users = u; _tenant = t; _currentUser = cu; }
    public async Task Handle(DeactivateUserCommand request, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(request.UserId, ct) ?? throw new NotFoundException("User", request.UserId);
        if (user.TenantId != _tenant.TenantId) throw new ForbiddenException();
        if (user.Id == _currentUser.UserId) throw new DomainException("User.CannotDeactivateSelf", "Cannot deactivate yourself.");
        user.Deactivate();
        await _users.SaveChangesAsync(ct);
    }
}

public sealed class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, PagedList<UserSummaryDto>>
{
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public GetUsersQueryHandler(IQueryDbContext db, ICurrentTenant t) { _db = db; _tenant = t; }
    public async Task<PagedList<UserSummaryDto>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var query = _db.Users.AsNoTracking().Include(u => u.Roles).Where(u => u.TenantId == tenantId);
        if (request.IsActive.HasValue) query = query.Where(u => u.IsActive == request.IsActive.Value);
        var total = await query.CountAsync(ct);
        var users = await query.OrderByDescending(u => u.CreatedAt).Skip(request.Pagination.Skip).Take(request.Pagination.Take).ToListAsync(ct);
        var items = users.Select(u => new UserSummaryDto(u.Id, u.Email, u.FullName, u.IsActive, u.EmailConfirmed, u.LastLoginAt, u.Roles.Select(r => r.Name).ToList(), u.CreatedAt)).ToList();
        return PagedList<UserSummaryDto>.Create(items, total, request.Pagination);
    }
}

public sealed class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDetailDto>
{
    private readonly IQueryDbContext _db;
    private readonly ICurrentTenant _tenant;
    public GetUserByIdQueryHandler(IQueryDbContext db, ICurrentTenant t) { _db = db; _tenant = t; }
    public async Task<UserDetailDto> Handle(GetUserByIdQuery request, CancellationToken ct)
    {
        var tenantId = _tenant.TenantId!.Value;
        var user = await _db.Users.AsNoTracking().Include(u => u.Roles).ThenInclude(r => r.Permissions).FirstOrDefaultAsync(u => u.Id == request.UserId && u.TenantId == tenantId, ct) ?? throw new NotFoundException("User", request.UserId);
        var perms = user.Roles.SelectMany(r => r.Permissions).Select(p => p.Code).Distinct().OrderBy(p => p).ToList();
        return new UserDetailDto(user.Id, user.Email, user.FirstName, user.LastName, user.FullName, user.IsActive, user.EmailConfirmed, user.IsLocked, user.Roles.Select(r => r.Name).ToList(), perms, user.CreatedAt);
    }
}
