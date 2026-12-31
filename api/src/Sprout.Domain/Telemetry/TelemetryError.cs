using Sprout.Domain.Common;

namespace Sprout.Domain.Telemetry;

/// <summary>A request that failed on our side, with what is needed to find its log lines.</summary>
public sealed class TelemetryError : Entity
{
    public const int MaxIdLength = 64;

    private TelemetryError() { }

    public DateTimeOffset At { get; private set; }

    public string Endpoint { get; private set; } = string.Empty;

    public int Status { get; private set; }

    public string Code { get; private set; } = string.Empty;

    /// <summary>The type of the exception. Null if the API did not log one, for example because it ran out of time.</summary>
    public string? Exception { get; private set; }

    /// <summary>Shared by every line that the API logged for the request. Null if it never got that far.</summary>
    public string? TraceId { get; private set; }

    /// <summary>The ID in API Gateway's own log.</summary>
    public string? GatewayRequestId { get; private set; }

    public static TelemetryError Create(
        DateTimeOffset at, string endpoint, int status, string code, string? exception, string? traceId,
        string? gatewayRequestId) =>
        new()
        {
            At = at.ToUniversalTime(),
            Endpoint = TelemetryTotal.Shorten(endpoint, TelemetryTotal.MaxNameLength),
            Status = status,
            Code = TelemetryTotal.Shorten(code, TelemetryTotal.MaxCodeLength),
            Exception = exception is null ? null : TelemetryTotal.Shorten(exception, TelemetryTotal.MaxNameLength),
            TraceId = traceId is null ? null : TelemetryTotal.Shorten(traceId, MaxIdLength),
            GatewayRequestId = gatewayRequestId is null ? null : TelemetryTotal.Shorten(gatewayRequestId, MaxIdLength),
        };
}
