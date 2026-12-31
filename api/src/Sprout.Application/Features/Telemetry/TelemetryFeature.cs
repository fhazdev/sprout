using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Telemetry.CollectTelemetry;

namespace Sprout.Application.Features.Telemetry;

internal static class TelemetryFeature
{
    /// <summary>Only for the daily job. The API cannot read logs.</summary>
    public static IServiceCollection AddTelemetryCollection(this IServiceCollection services) =>
        services.AddCommandHandler<CollectTelemetryCommand, CollectTelemetryHandler>();
}
