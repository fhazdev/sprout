namespace Sprout.Application.Features.Telemetry;

public sealed class TelemetryJobOptions
{
    /// <summary>How long CloudWatch keeps log lines. Days that are missing are filled in for as long as it does.</summary>
    public int LogRetentionDays { get; set; } = 7;

    /// <summary>
    /// Where days begin and end, such as "America/Phoenix". Changing it makes saved days overlap with new ones.
    /// </summary>
    public string TimeZone { get; set; } = "UTC";
}
