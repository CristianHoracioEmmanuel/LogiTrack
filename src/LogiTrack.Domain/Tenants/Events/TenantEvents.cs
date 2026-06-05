namespace LogiTrack.Domain.Tenants.Events;
using LogiTrack.Domain.Common;

public sealed record TenantCreatedEvent(Guid TenantId, string Name, string Identifier) : DomainEvent;
public sealed record TenantSuspendedEvent(Guid TenantId, string Reason) : DomainEvent;
public sealed record TenantCancelledEvent(Guid TenantId) : DomainEvent;
