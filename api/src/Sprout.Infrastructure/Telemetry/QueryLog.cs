using System.Data.Common;
using System.Diagnostics;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Sprout.Application.Telemetry;

namespace Sprout.Infrastructure.Telemetry;

/// <summary>
/// Logs every database query with its name, time and rows. For some reads it also asks Postgres how many rows it had
/// to look at. It never logs SQL, values or query plans.
/// </summary>
internal sealed class QueryLog(OperationLog operations, IOptions<TelemetryOptions> options, ILogger<QueryLog> logger)
    : DbCommandInterceptor
{
    // A context runs one query at a time, and has its own QueryLog.
    private long _started;
    private CommandSource _source;

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        _started = Stopwatch.GetTimestamp();
        _source = eventData.CommandSource;
        return ValueTask.FromResult(result);
    }

    public override async ValueTask<InterceptionResult> DataReaderClosingAsync(
        DbCommand command, DataReaderClosingEventData eventData, InterceptionResult result)
    {
        // The last read finds no row, unless EF stopped early.
        var reader = (NpgsqlDataReader)eventData.DataReader;
        var rows = reader.IsOnRow ? eventData.ReadCount : Math.Max(eventData.ReadCount - 1, 0);

        // The connection can only run one thing at a time, so this frees it for measuring.
        await reader.CloseAsync();
        var elapsed = Stopwatch.GetElapsedTime(_started);
        var name = NameOf(command, _source);

        if (_source is not (CommandSource.LinqQuery or CommandSource.FromSqlQuery))
        {
            logger.LogInformation(
                "{Query} changed {Rows} rows in {Ms} ms", name, reader.RecordsAffected, Milliseconds(elapsed));
        }
        else if (ShouldMeasure(elapsed) && await MeasureAsync((NpgsqlCommand)command, name) is { } plan)
        {
            logger.LogInformation(
                "{Query} returned {Rows} rows in {Ms} ms and scanned {Scanned}, using {Indexes} and all of {FullScans}",
                name, rows, Milliseconds(elapsed), plan.Scanned, plan.Indexes, plan.FullScans);
        }
        else
        {
            logger.LogInformation("{Query} returned {Rows} rows in {Ms} ms", name, rows, Milliseconds(elapsed));
        }

        return result;
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "{Query} changed {Rows} rows in {Ms} ms",
            NameOf(command, eventData.CommandSource), result, Milliseconds(eventData.Duration));
        return ValueTask.FromResult(result);
    }

    public override Task CommandFailedAsync(
        DbCommand command, CommandErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "{Query} failed with {Error} in {Ms} ms",
            NameOf(command, eventData.CommandSource),
            (eventData.Exception as PostgresException)?.SqlState ?? eventData.Exception.GetType().Name,
            Milliseconds(eventData.Duration));
        return Task.CompletedTask;
    }

    /// <summary>
    /// Joins the running operation and the query's tag, such as "GetList.Items". EF writes the tag as a comment on
    /// the first line.
    /// </summary>
    private string NameOf(DbCommand command, CommandSource source)
    {
        var sql = command.CommandText;
        var name = sql.StartsWith("-- ", StringComparison.Ordinal) ? sql[3..].Split('\n', 2)[0].Trim()
            : source == CommandSource.SaveChanges ? "Save"
            : "Unnamed";

        return operations.Current is null ? name : $"{operations.Current}.{name}";
    }

    private bool ShouldMeasure(TimeSpan elapsed) =>
        elapsed.TotalMilliseconds >= options.Value.SlowReadMilliseconds
        || RandomNumberGenerator.GetInt32(100) < options.Value.MeasuredReadPercent;

    /// <summary>Runs a read again, so that Postgres reports how it found the rows.</summary>
    /// <returns>Null if it could not be measured, which must not fail the request.</returns>
    private async Task<QueryPlan?> MeasureAsync(NpgsqlCommand command, string name)
    {
        // An error would also end the transaction.
        if (command.Transaction is not null)
        {
            return null;
        }

        var started = Stopwatch.GetTimestamp();
        try
        {
            await using var explain = command.Clone();
            explain.CommandText =
                $"EXPLAIN (ANALYZE, TIMING OFF, BUFFERS OFF, FORMAT JSON) {command.CommandText}";
            explain.CommandTimeout = 5;
            return QueryPlan.Parse((string)(await explain.ExecuteScalarAsync())!);
        }
        catch (DbException exception)
        {
            logger.LogWarning("{Query} could not be measured: {Error}", name, exception.SqlState);
            return null;
        }
        finally
        {
            operations.AddMeasuringTime(Stopwatch.GetElapsedTime(started));
        }
    }

    private static double Milliseconds(TimeSpan time) => Math.Round(time.TotalMilliseconds, 1);
}
