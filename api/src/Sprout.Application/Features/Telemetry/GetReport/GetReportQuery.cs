namespace Sprout.Application.Features.Telemetry.GetReport;

/// <param name="Days">How many days to cover, up to the last one that has been added up.</param>
public sealed record GetReportQuery(int Days) : IQuery<ReportResponse>;
