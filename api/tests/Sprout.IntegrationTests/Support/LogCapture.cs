using System.Collections.Concurrent;
using System.Diagnostics;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Sprout.IntegrationTests.Support;

/// <summary>Keeps every log line, so that tests can read what a request logged.</summary>
public sealed class LogCapture : ILogEventSink
{
    private static readonly CompactJsonFormatter _json = new();

    private readonly ConcurrentQueue<LogEvent> _lines = [];

    public void Emit(LogEvent logEvent) => _lines.Enqueue(logEvent);

    /// <summary>
    /// The lines from this person's requests, which all share their trace ID. A request writes its last line just after
    /// it answers, so this waits for it.
    /// </summary>
    public async Task<IReadOnlyList<LogEvent>> ForAsync(Person person)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var lines = For(person.TraceId);
            if (lines.Count(line => line.Properties.ContainsKey("Route")) >= person.RequestCount)
            {
                return lines;
            }

            await Task.Delay(25, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("Some requests were not logged.");
    }

    public IReadOnlyList<LogEvent> For(ActivityTraceId traceId) =>
        [.. _lines.Where(line => line.TraceId == traceId)];

    /// <summary>The line as CloudWatch gets it.</summary>
    public static string ToJson(LogEvent line)
    {
        using var writer = new StringWriter();
        _json.Format(line, writer);
        return writer.ToString();
    }
}
