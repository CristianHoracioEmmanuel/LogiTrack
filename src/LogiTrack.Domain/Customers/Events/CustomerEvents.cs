namespace LogiTrack.Domain.Customers.Events;
using LogiTrack.Domain.Common;

public sealed record CustomerCreatedEvent(Guid CustomerId, Guid TenantId, string Name) : DomainEvent;
public sealed record CustomerArchivedEvent(Guid CustomerId, Guid TenantId) : DomainEvent;
