using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Sprout.Application.Telemetry;

namespace Sprout.IntegrationTests.Support;

/// <summary>Fails any query in a handler that has no name, because the reports could not tell what it was.</summary>
public sealed class RequireQueryNames : DbCommandInterceptor
{
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        var operation = eventData.Context!.GetService<OperationLog>().Current;
        if (operation is not null
            && eventData.CommandSource != CommandSource.SaveChanges
            && !command.CommandText.StartsWith("-- ", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"A query in {operation} has no name. Add TagWith to it.");
        }

        return ValueTask.FromResult(result);
    }
}
