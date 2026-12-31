using System.Runtime.CompilerServices;
using Amazon.CloudWatchLogs;
using Amazon.CloudWatchLogs.Model;
using Microsoft.Extensions.Options;
using Sprout.Application.Abstractions;

namespace Sprout.Infrastructure.Telemetry;

/// <summary>Reads whole lines, which is free. CloudWatch's own queries charge for the data they search.</summary>
internal sealed class CloudWatchLogArchive(IAmazonCloudWatchLogs cloudWatch, IOptions<TelemetrySourceOptions> options)
    : ILogArchive
{
    public async IAsyncEnumerable<LogLine> ReadAsync(
        LogSource source, DateTimeOffset from, DateTimeOffset to, [EnumeratorCancellation] CancellationToken ct)
    {
        var request = new FilterLogEventsRequest
        {
            LogGroupName = source == LogSource.Api ? options.Value.ApiLogGroup : options.Value.GatewayLogGroup,
            StartTime = from.ToUnixTimeMilliseconds(),
            EndTime = to.ToUnixTimeMilliseconds() - 1, // CloudWatch includes the end.
        };

        // A page can be empty and still not be the last.
        do
        {
            var page = await cloudWatch.FilterLogEventsAsync(request, ct);
            foreach (var line in page.Events ?? [])
            {
                yield return new LogLine(
                    DateTimeOffset.FromUnixTimeMilliseconds(line.Timestamp ?? request.StartTime.Value), line.Message);
            }

            request.NextToken = page.NextToken;
        }
        while (!string.IsNullOrEmpty(request.NextToken));
    }
}
