using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Sprout.IntegrationTests.Support;

/// <summary>
/// Runs something just before a request saves, so a test can put two requests in the order that causes trouble.
/// </summary>
public sealed class BeforeSave : SaveChangesInterceptor
{
    private readonly ConcurrentDictionary<Guid, (Func<DbContext, bool> Matches, Func<Task> Action)> _actions = [];

    /// <summary>Runs the action once, before the first save that matches.</summary>
    public void Once(Func<DbContext, bool> matches, Func<Task> action) =>
        _actions[Guid.NewGuid()] = (matches, action);

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        foreach (var (key, (matches, action)) in _actions)
        {
            if (matches(eventData.Context!) && _actions.TryRemove(key, out _))
            {
                await action();
            }
        }

        return result;
    }
}
