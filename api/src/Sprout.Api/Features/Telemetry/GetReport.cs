using Sprout.Application.Features.Telemetry.GetReport;

namespace Sprout.Api.Features.Telemetry;

internal static class GetReport
{
    public static void MapGetReport(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/report", async (
                IQueryHandler<GetReportQuery, ReportResponse> handler, CancellationToken ct, int days = 30) =>
                TypedResults.Ok(await handler.Handle(new GetReportQuery(days), ct)))
            .WithName(nameof(GetReport))
            .WithTags("Telemetry")
            .WithSummary("Traffic, speed, errors and limits, for the app owner only");
}
