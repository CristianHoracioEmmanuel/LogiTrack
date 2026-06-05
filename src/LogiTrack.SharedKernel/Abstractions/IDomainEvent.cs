namespace LogiTrack.SharedKernel.Abstractions;

public interface IDomainEvent : MediatR.INotification
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
}
