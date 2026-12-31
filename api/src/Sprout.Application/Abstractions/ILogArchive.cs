namespace Sprout.Application.Abstractions;

/// <summary>Reads back the log lines that the API and API Gateway wrote.</summary>
public interface ILogArchive
{
    /// <param name="to">Lines from this time on are left out.</param>
    IAsyncEnumerable<LogLine> ReadAsync(LogSource source, DateTimeOffset from, DateTimeOffset to, CancellationToken ct);
}

public enum LogSource
{
    Api,
    Gateway,
}

public sealed record LogLine(DateTimeOffset At, string Text);
