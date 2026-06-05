namespace LogiTrack.Domain.Common;
using LogiTrack.SharedKernel.Abstractions;

public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
