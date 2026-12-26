using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Sprout.Application.Telemetry;

/// <summary>
/// Logs every command and query, and tells the database log which one is running. There is one for each request.
/// </summary>
/// <remarks>Never log what a command or query contains. It can hold item text and email addresses.</remarks>
public sealed class OperationLog(ILogger<OperationLog> logger)
{
    /// <summary>The command or query that is running, such as "GetList". Null between them.</summary>
    public string? Current { get; private set; }

    /// <summary>
    /// How long this request has spent measuring its own queries. It is left out of the logged times, so that
    /// measuring a slow query does not make it look slower.
    /// </summary>
    public TimeSpan MeasuringTime { get; private set; }

    public void AddMeasuringTime(TimeSpan time) => MeasuringTime += time;

    internal async Task<TResult> RunAsync<TOperation, TResult>(Func<Task<TResult>> handle)
    {
        var name = NameOf(typeof(TOperation));
        var started = Stopwatch.GetTimestamp();
        var measuredBefore = MeasuringTime;
        var outcome = "Ok";
        Current = name;

        try
        {
            return await handle();
        }
        catch (Exception exception)
        {
            outcome = exception.GetType().Name;
            throw;
        }
        finally
        {
            Current = null;
            var elapsed = Stopwatch.GetElapsedTime(started) - (MeasuringTime - measuredBefore);
            logger.LogInformation(
                "{Operation} finished with {Outcome} in {Ms} ms",
                name, outcome, Math.Round(elapsed.TotalMilliseconds, 1));
        }
    }

    /// <summary>Turns GetListQuery into "GetList", which is also the name of its folder.</summary>
    private static string NameOf(Type operation)
    {
        var name = operation.Name;
        var suffix = name.EndsWith("Query", StringComparison.Ordinal) ? "Query" : "Command";
        return name[..^suffix.Length];
    }
}
