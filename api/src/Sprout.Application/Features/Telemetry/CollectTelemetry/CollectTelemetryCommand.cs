namespace Sprout.Application.Features.Telemetry.CollectTelemetry;

/// <summary>Adds up the logs of every full day that has not been added up yet, and saves the totals.</summary>
public sealed record CollectTelemetryCommand : ICommand;
