using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Sprout.Domain.Common;

namespace Sprout.Infrastructure.Persistence;

/// <summary>Fills in when entities were created and updated. Everything in one save gets the same time.</summary>
internal sealed class SetEntityTimes(TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        SetTimes(eventData.Context!);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        SetTimes(eventData.Context!);
        return ValueTask.FromResult(result);
    }

    private void SetTimes(DbContext db)
    {
        var now = clock.GetUtcNow();
        foreach (var entry in db.ChangeTracker.Entries<Entity>())
        {
            entry.Entity.SetTimes(now, isNew: entry.State == EntityState.Added);
        }
    }
}
