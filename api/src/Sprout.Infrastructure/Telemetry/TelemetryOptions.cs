namespace Sprout.Infrastructure.Telemetry;

public sealed class TelemetryOptions
{
    /// <summary>How many reads to measure, from 0 to 100. Measuring runs the read a second time.</summary>
    public int MeasuredReadPercent { get; set; } = 5;

    /// <summary>Reads that take this long are always measured.</summary>
    public int SlowReadMilliseconds { get; set; } = 200;

    /// <summary>Connections that take this long are logged. It usually means that Neon was asleep.</summary>
    public int SlowConnectionMilliseconds { get; set; } = 100;
}
