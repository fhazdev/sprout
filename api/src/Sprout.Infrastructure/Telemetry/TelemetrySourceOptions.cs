namespace Sprout.Infrastructure.Telemetry;

/// <summary>Where the daily job reads from. Anything left empty is skipped, except the log groups.</summary>
public sealed class TelemetrySourceOptions
{
    public string ApiLogGroup { get; set; } = string.Empty;

    public string GatewayLogGroup { get; set; } = string.Empty;

    /// <summary>The AWS account that <see cref="Budget" /> is in.</summary>
    public string AccountId { get; set; } = string.Empty;

    /// <summary>The name of the budget that covers every cost. It knows this month's spend, and asking it is free.</summary>
    public string Budget { get; set; } = string.Empty;
}

public sealed class NeonOptions
{
    public string ProjectId { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;
}
