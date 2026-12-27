using System.Data.Common;
using System.Text;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Compact;

namespace Sprout.Api.Telemetry;

/// <summary>
/// Writes a log line as JSON, without the messages of any errors. A message can repeat what someone typed, for example
/// when Postgres cannot read a value. The types and stack traces are kept, to show what went wrong and where.
/// </summary>
public sealed class PrivateJsonFormatter : ITextFormatter
{
    private readonly CompactJsonFormatter _json = new();

    public void Format(LogEvent logEvent, TextWriter output) =>
        _json.Format(logEvent.Exception is null ? logEvent : WithoutMessages(logEvent, logEvent.Exception), output);

    private static LogEvent WithoutMessages(LogEvent line, Exception exception)
    {
        var properties = line.Properties
            .Select(property => new LogEventProperty(property.Key, property.Value))
            .Append(new LogEventProperty("Exception", new ScalarValue(Describe(exception))));

        return new LogEvent(
            line.Timestamp, line.Level, exception: null, line.MessageTemplate, properties,
            line.TraceId ?? default, line.SpanId ?? default);
    }

    private static string Describe(Exception exception)
    {
        var text = new StringBuilder();
        for (var current = exception; current is not null; current = current.InnerException)
        {
            text.Append(current.GetType().FullName);
            if (current is DbException { SqlState: { } state })
            {
                text.Append(" (").Append(state).Append(')');
            }

            text.Append('\n').Append(current.StackTrace).Append('\n');
        }

        return text.ToString();
    }
}
