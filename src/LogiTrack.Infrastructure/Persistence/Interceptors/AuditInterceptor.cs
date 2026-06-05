namespace LogiTrack.Infrastructure.Persistence.Interceptors;
using LogiTrack.Application.Contracts;
using LogiTrack.SharedKernel.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

public sealed class AuditInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;
    public AuditInterceptor(ICurrentUser currentUser, IDateTimeProvider dateTimeProvider) { _currentUser = currentUser; _dateTimeProvider = dateTimeProvider; }
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (eventData.Context is not null) Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }
    private void Apply(DbContext context)
    {
        var now = _dateTimeProvider.UtcNow;
        var actor = _currentUser.Email ?? _currentUser.UserId?.ToString() ?? "system";
        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.SetCreatedAudit(actor, now);
            else if (entry.State == EntityState.Modified && !entry.Entity.IsDeleted) entry.Entity.SetUpdatedAudit(actor, now);
        }
    }
}
