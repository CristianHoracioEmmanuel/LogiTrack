namespace LogiTrack.Infrastructure.Persistence.Interceptors;
using LogiTrack.Application.Contracts;
using LogiTrack.SharedKernel.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

public sealed class SoftDeleteInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUser _currentUser;
    public SoftDeleteInterceptor(ICurrentUser currentUser) => _currentUser = currentUser;
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (eventData.Context is not null) Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }
    private void Apply(DbContext context)
    {
        var actor = _currentUser.Email ?? "system";
        foreach (var entry in context.ChangeTracker.Entries<ISoftDeletable>().Where(e => e.State == EntityState.Deleted).ToList())
        {
            entry.State = EntityState.Modified;
            entry.Entity.Delete(actor);
        }
    }
}
