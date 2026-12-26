using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Sprout.Infrastructure.Telemetry;

/// <summary>Logs slow connections, to show how much time Neon adds when it has to wake up.</summary>
internal sealed class ConnectionLog(IOptions<TelemetryOptions> options, ILogger<ConnectionLog> logger)
    : DbConnectionInterceptor
{
    public override Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        var elapsed = eventData.Duration.TotalMilliseconds;
        if (elapsed >= options.Value.SlowConnectionMilliseconds)
        {
            logger.LogInformation("Connecting to the database took {ConnectMs} ms", Math.Round(elapsed, 1));
        }

        return Task.CompletedTask;
    }
}
