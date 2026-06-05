namespace LogiTrack.Domain.Shipments;
using LogiTrack.SharedKernel.Base;

public sealed class TrackingEvent : BaseEntity
{
    public Guid ShipmentId { get; private set; }
    public ShipmentStatus Status { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string? Location { get; private set; }
    public DateTime OccurredAt { get; private set; }
    private TrackingEvent() { }
    internal static TrackingEvent Create(Guid shipmentId, ShipmentStatus status, string description, string? location) =>
        new() { Id = Guid.NewGuid(), ShipmentId = shipmentId, Status = status, Description = description.Trim(), Location = location?.Trim(), OccurredAt = DateTime.UtcNow };
}
