using Amazon;
using Amazon.Budgets;
using Amazon.CloudWatchLogs;
using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Abstractions;

namespace Sprout.Infrastructure.Telemetry;

internal static class TelemetrySources
{
    public static IServiceCollection AddTelemetrySources(this IServiceCollection services)
    {
        services.AddOptions<TelemetrySourceOptions>().BindConfiguration("TelemetryJob");
        services.AddOptions<NeonOptions>().BindConfiguration("Neon");
        services.AddSingleton<IAmazonCloudWatchLogs>(_ => new AmazonCloudWatchLogsClient());

        // Budgets has one address for every region, and signs in through this one.
        services.AddSingleton<IAmazonBudgets>(_ => new AmazonBudgetsClient(RegionEndpoint.USEast1));
        services.AddScoped<ILogArchive, CloudWatchLogArchive>();
        services.AddHttpClient<IUsageReader, UsageReader>(client =>
        {
            client.BaseAddress = new Uri("https://console.neon.tech/api/v2/");
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        return services;
    }
}
