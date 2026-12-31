namespace Sprout.Domain.Telemetry;

/// <summary>How often something happened in one hour or one day, and how long it took. Times are in UTC.</summary>
public sealed class TelemetryTotal
{
    public const int MaxNameLength = 200;
    public const int MaxCodeLength = 100;

    /// <summary>
    /// The upper end of each range that durations are counted in, in milliseconds. The last range has no end. Saved
    /// totals depend on these, so changing them makes older percentiles wrong.
    /// </summary>
    private static readonly double[] _limits =
        [1, 2, 5, 10, 25, 50, 75, 100, 150, 200, 300, 400, 500, 750, 1000, 1500, 2000, 3000, 5000, 7500, 10000, 15000, 30000];

    private TelemetryTotal() { }

    public TelemetryPeriod Period { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public TelemetryKind Kind { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>The HTTP status of requests, and 0 for anything else.</summary>
    public int Status { get; private set; }

    /// <summary>Why a request was refused or a query failed. Empty if neither happened.</summary>
    public string Code { get; private set; } = string.Empty;

    public int Count { get; private set; }

    public double TotalMs { get; private set; }

    public double MaxMs { get; private set; }

    /// <summary>How many fell in each range of durations. Percentiles are worked out from this.</summary>
    public int[] Durations { get; private set; } = new int[_limits.Length + 1];

    /// <summary>For requests, the queries they ran.</summary>
    public int Queries { get; private set; }

    /// <summary>For queries, the rows they returned or changed.</summary>
    public long Rows { get; private set; }

    /// <summary>For queries, the rows returned by those that were measured. Compare it with <see cref="ScannedRows" />.</summary>
    public long MeasuredRows { get; private set; }

    /// <summary>For queries that were measured, the rows Postgres had to look at.</summary>
    public long ScannedRows { get; private set; }

    public static TelemetryTotal Create(
        TelemetryPeriod period, DateTimeOffset at, TelemetryKind kind, string name, int status = 0, string code = "")
    {
        var time = at.UtcDateTime;
        return new()
        {
            Period = period,
            StartsAt = new DateTimeOffset(time.Date, TimeSpan.Zero).AddHours(period == TelemetryPeriod.Hour ? time.Hour : 0),
            Kind = kind,
            Name = Shorten(name, MaxNameLength),
            Status = status,
            Code = Shorten(code, MaxCodeLength),
        };
    }

    public void Add(double ms = 0, int queries = 0, long rows = 0, long? scanned = null)
    {
        Count++;
        TotalMs += ms;
        MaxMs = Math.Max(MaxMs, ms);
        var range = Array.FindIndex(_limits, limit => ms <= limit);
        Durations[range < 0 ? _limits.Length : range]++;
        Queries += queries;
        Rows += rows;
        if (scanned is not null)
        {
            MeasuredRows += rows;
            ScannedRows += scanned.Value;
        }
    }

    /// <summary>Names come from log lines. One that is too long must not stop the rest from being saved.</summary>
    internal static string Shorten(string text, int length) => text.Length <= length ? text : text[..length];
}
