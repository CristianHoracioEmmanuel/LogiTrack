namespace LogiTrack.Domain.Shipments;
using LogiTrack.Domain.Shipments.Events;
using LogiTrack.SharedKernel.Base;
using LogiTrack.SharedKernel.Exceptions;

public sealed class Shipment : AggregateRoot, ITenantScoped
{
    private readonly List<TrackingEvent> _trackingEvents = [];
    public Guid TenantId { get; private set; }
    public Guid OrderId { get; private set; }
    public string TrackingNumber { get; private set; } = string.Empty;
    public string Carrier { get; private set; } = string.Empty;
    public ShipmentStatus Status { get; private set; }
    public DateTime? EstimatedDeliveryDate { get; private set; }
    public DateTime? ActualDeliveryDate { get; private set; }
    public IReadOnlyList<TrackingEvent> TrackingEvents => _trackingEvents.AsReadOnly();

    private Shipment() { }

    public static Shipment Create(Guid tenantId, Guid orderId, string trackingNumber, string carrier, DateTime? estimatedDelivery = null)
    {
        if (string.IsNullOrWhiteSpace(trackingNumber)) throw new ArgumentException("Tracking number required.", nameof(trackingNumber));
        if (string.IsNullOrWhiteSpace(carrier)) throw new ArgumentException("Carrier required.", nameof(carrier));
        var s = new Shipment { Id = Guid.NewGuid(), TenantId = tenantId, OrderId = orderId,
            TrackingNumber = trackingNumber.Trim().ToUpperInvariant(), Carrier = carrier.Trim(),
            Status = ShipmentStatus.Pending, EstimatedDeliveryDate = estimatedDelivery };
        s._trackingEvents.Add(TrackingEvent.Create(s.Id, ShipmentStatus.Pending, "Shipment created.", null));
        s.RaiseDomainEvent(new ShipmentCreatedEvent(s.Id, tenantId, orderId, trackingNumber));
        return s;
    }

    public void AddTrackingEvent(ShipmentStatus status, string description, string? location = null)
    {
        if (Status == ShipmentStatus.Delivered || Status == ShipmentStatus.Returned)
            throw new DomainException("Shipment.Terminal", "Cannot add tracking events to a terminal shipment.");
        Status = status;
        _trackingEvents.Add(TrackingEvent.Create(Id, status, description, location));
        if (status == ShipmentStatus.Delivered) { ActualDeliveryDate = DateTime.UtcNow; RaiseDomainEvent(new ShipmentDeliveredEvent(Id, TenantId, OrderId)); }
    }
}
