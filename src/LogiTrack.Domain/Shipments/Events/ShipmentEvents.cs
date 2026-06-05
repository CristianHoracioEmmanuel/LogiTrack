namespace LogiTrack.Domain.Shipments.Events;
using LogiTrack.Domain.Common;

public sealed record ShipmentCreatedEvent(Guid ShipmentId, Guid TenantId, Guid OrderId, string TrackingNumber) : DomainEvent;
public sealed record ShipmentDeliveredEvent(Guid ShipmentId, Guid TenantId, Guid OrderId) : DomainEvent;
