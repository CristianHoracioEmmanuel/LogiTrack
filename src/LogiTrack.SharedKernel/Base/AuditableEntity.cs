namespace LogiTrack.SharedKernel.Base;

public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTime? DeletedAt { get; }
    string? DeletedBy { get; }
    void Delete(string deletedBy);
}

public interface ITenantScoped
{
    Guid TenantId { get; }
}

public abstract class AuditableEntity : BaseEntity, ISoftDeletable
{
    public DateTime CreatedAt { get; protected set; }
    public string CreatedBy { get; protected set; } = string.Empty;
    public DateTime? UpdatedAt { get; protected set; }
    public string? UpdatedBy { get; protected set; }
    public bool IsDeleted { get; protected set; }
    public DateTime? DeletedAt { get; protected set; }
    public string? DeletedBy { get; protected set; }

    protected AuditableEntity() { }
    protected AuditableEntity(Guid id) : base(id) { }

    public virtual void Delete(string deletedBy)
    {
        if (IsDeleted)
            throw new InvalidOperationException($"Entity {Id} is already deleted.");
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeletedBy = deletedBy;
    }

    public void SetCreatedAudit(string createdBy, DateTime createdAt)
    {
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    public void SetUpdatedAudit(string updatedBy, DateTime updatedAt)
    {
        UpdatedBy = updatedBy;
        UpdatedAt = updatedAt;
    }
}
