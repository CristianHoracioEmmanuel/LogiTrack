namespace LogiTrack.Domain.Identity.Events;
using LogiTrack.Domain.Common;

public sealed record UserCreatedEvent(Guid UserId, Guid TenantId, string Email) : DomainEvent;
public sealed record UserDeactivatedEvent(Guid UserId, Guid TenantId) : DomainEvent;
public sealed record UserRoleAssignedEvent(Guid UserId, Guid TenantId, string RoleName) : DomainEvent;
