using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Telemetry.CollectTelemetry;
using Sprout.Application.Features.Telemetry.GetReport;

namespace Sprout.Application.Features.Telemetry;

internal static class TelemetryFeature
{
    /// <summary>Only for the daily job. The API cannot read logs.</summary>
    public static IServiceCollection AddTelemetryCollection(this IServiceCollection services) =>
        services
            .AddSingleton<TelemetryCalendar>()
            .AddCommandHandler<CollectTelemetryCommand, CollectTelemetryHandler>();

    public static IServiceCollection AddTelemetryReport(this IServiceCollection services) =>
        services
            .AddSingleton<TelemetryCalendar>()
            .AddQueryHandler<GetReportQuery, ReportResponse, GetReportHandler>();
}
