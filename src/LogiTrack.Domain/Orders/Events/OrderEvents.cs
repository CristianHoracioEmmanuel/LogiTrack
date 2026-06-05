namespace LogiTrack.Domain.Orders.Events;
using LogiTrack.Domain.Common;

public sealed record OrderCreatedEvent(Guid OrderId, Guid TenantId, string OrderNumber, Guid CustomerId) : DomainEvent;
public sealed record OrderConfirmedEvent(Guid OrderId, Guid TenantId, string OrderNumber, Guid CustomerId) : DomainEvent;
public sealed record OrderDispatchedEvent(Guid OrderId, Guid TenantId, string OrderNumber) : DomainEvent;
public sealed record OrderDeliveredEvent(Guid OrderId, Guid TenantId, string OrderNumber, Guid CustomerId, Money TotalAmount) : DomainEvent;
public sealed record OrderCancelledEvent(Guid OrderId, Guid TenantId, string OrderNumber, bool WasConfirmed, string Reason) : DomainEvent;
