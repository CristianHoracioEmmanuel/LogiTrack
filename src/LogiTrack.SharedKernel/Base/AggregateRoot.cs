namespace LogiTrack.SharedKernel.Base;

using LogiTrack.SharedKernel.Abstractions;

public abstract class AggregateRoot : AuditableEntity, IAggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    [System.ComponentModel.DataAnnotations.Timestamp]
    public uint RowVersion { get; private set; }

    protected AggregateRoot() { }
    protected AggregateRoot(Guid id) : base(id) { }

    protected void RaiseDomainEvent(IDomainEvent domainEvent)
        => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
