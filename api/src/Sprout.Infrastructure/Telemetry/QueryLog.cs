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

        // Postgres can start to send rows and then fail, which EF does not report. Npgsql only knows what kind of
        // statement it was once Postgres has finished it.
#pragma warning disable CS0618 // Obsolete, but Npgsql has no other way to tell.
        var statements = reader.Statements.ToList();
#pragma warning restore CS0618

        // The connection can only run one thing at a time, so this frees it for measuring.
        await reader.CloseAsync();
        var isComplete = statements.TrueForAll(statement => statement.StatementType != StatementType.Unknown);
        var elapsed = Stopwatch.GetElapsedTime(_started);
        var ms = Milliseconds(elapsed);
        var name = NameOf(command, _source);

        if (!isComplete)
        {
            logger.LogWarning("{Query} failed with {Error} in {Ms} ms", name, "Incomplete", ms);
        }
        else if (_source is not (CommandSource.LinqQuery or CommandSource.FromSqlQuery))
        {
            logger.LogInformation(
                "{Query} changed {Rows} rows in {Ms} ms", name, reader.RecordsAffected, ms);
        }
        else if (ShouldMeasure(elapsed) && await MeasureAsync((NpgsqlCommand)command, name) is { } plan)
        {
            logger.LogInformation(
                "{Query} returned {Rows} rows in {Ms} ms and scanned {Scanned}, using {Indexes} and all of {FullScans}",
                name, rows, ms, plan.Scanned, plan.Indexes, plan.FullScans);
        }
        else
        {
            logger.LogInformation("{Query} returned {Rows} rows in {Ms} ms", name, rows, ms);
        }

        return result;
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        var name = NameOf(command, eventData.CommandSource);
        var ms = Milliseconds(eventData.Duration);
        logger.LogInformation("{Query} changed {Rows} rows in {Ms} ms", name, result, ms);
        return ValueTask.FromResult(result);
    }

    public override Task CommandFailedAsync(
        DbCommand command, CommandErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        var name = NameOf(command, eventData.CommandSource);
        var error = (eventData.Exception as PostgresException)?.SqlState ?? eventData.Exception.GetType().Name;
        var ms = Milliseconds(eventData.Duration);
        logger.LogWarning("{Query} failed with {Error} in {Ms} ms", name, error, ms);
        return Task.CompletedTask;
    }

    public override Task CommandCanceledAsync(
        DbCommand command, CommandEndEventData eventData, CancellationToken cancellationToken = default)
    {
        var name = NameOf(command, eventData.CommandSource);
        var ms = Milliseconds(eventData.Duration);
        logger.LogInformation("{Query} failed with {Error} in {Ms} ms", name, "Canceled", ms);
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

            // This only puts fixed text before SQL that has already run. Its values are still parameters.
#pragma warning disable S2077
            explain.CommandText =
                $"EXPLAIN (ANALYZE, TIMING OFF, BUFFERS OFF, FORMAT JSON) {command.CommandText}";
#pragma warning restore S2077

            explain.CommandTimeout = 5;
            return QueryPlan.Parse((string)(await explain.ExecuteScalarAsync())!);
        }
        catch (DbException exception)
        {
            logger.LogWarning("{MeasuredQuery} could not be measured: {MeasureError}", name, exception.SqlState);
            return null;
        }
        finally
        {
            operations.AddMeasuringTime(Stopwatch.GetElapsedTime(started));
        }
    }

    private static double Milliseconds(TimeSpan time) => Math.Round(time.TotalMilliseconds, 1);
}
