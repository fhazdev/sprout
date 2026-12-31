using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sprout.Domain.Telemetry;

namespace Sprout.Application.Features.Telemetry.CollectTelemetry;

internal sealed class CollectTelemetryHandler(
    IAppDbContext db,
    ILogArchive logs,
    IUsageReader usage,
    IOptions<TelemetryJobOptions> options,
    TimeProvider clock,
    ILogger<CollectTelemetryHandler> logger)
    : ICommandHandler<CollectTelemetryCommand>
{
    /// <summary>How long totals by hour, and errors, are kept. Totals by day are kept for good.</summary>
    private const int DetailDays = 90;

    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    public async Task Handle(CollectTelemetryCommand command, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), _timeZone).DateTime);

        // CloudWatch has already deleted part of the day before this one.
        var first = today.AddDays(1 - options.Value.LogRetentionDays);
        var collected = await db.TelemetryDays
            .TagWith("Days").Where(saved => saved.Day >= first).Select(saved => saved.Day).ToListAsync(ct);

        for (var day = first; day < today; day = day.AddDays(1))
        {
            if (!collected.Contains(day))
            {
                await CollectAsync(day, ct);
            }
        }

        await DeleteOldDetailAsync(StartOf(today.AddDays(-DetailDays)), ct);
        await SaveUsageAsync(today.AddDays(-1), ct);
    }

    /// <summary>Saves a day in one go, so it is either complete or still missing.</summary>
    private async Task CollectAsync(DateOnly day, CancellationToken ct)
    {
        var (from, to) = (StartOf(day), StartOf(day.AddDays(1)));
        var report = new DayReport(from);
        await foreach (var line in logs.ReadAsync(LogSource.Api, from, to, ct))
        {
            report.AddApiLine(line);
        }

        await foreach (var line in logs.ReadAsync(LogSource.Gateway, from, to, ct))
        {
            report.AddGatewayLine(line);
        }

        var (totals, errors) = report.Finish();
        db.TelemetryTotals.AddRange(totals);
        db.TelemetryErrors.AddRange(errors);
        db.TelemetryDays.Add(TelemetryDay.Create(day));
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Collected {Day:yyyy-MM-dd}: {Totals} totals and {Errors} errors", day, totals.Count, errors.Count);
        if (report.Unreadable > 0)
        {
            logger.LogWarning("{Unreadable} log lines on {Day:yyyy-MM-dd} could not be read", report.Unreadable, day);
        }
    }

    private async Task DeleteOldDetailAsync(DateTimeOffset before, CancellationToken ct)
    {
        await db.TelemetryTotals
            .TagWith("OldHours")
            .Where(total => total.Period == TelemetryPeriod.Hour && total.StartsAt < before)
            .ExecuteDeleteAsync(ct);
        await db.TelemetryErrors.TagWith("OldErrors").Where(error => error.At < before).ExecuteDeleteAsync(ct);
    }

    /// <summary>
    /// Saves every figure that can be read, and then fails if one could not be, so that the job's alarm goes off.
    /// </summary>
    private async Task SaveUsageAsync(DateOnly yesterday, CancellationToken ct)
    {
        var (databaseBytes, databaseFailure) = await TryAsync(usage.GetDatabaseBytesAsync);
        var (neon, neonFailure) = await TryAsync(usage.GetNeonUsageAsync);
        var (awsSpend, awsFailure) = await TryAsync(usage.GetAwsSpendAsync);

        var day = await db.TelemetryDays.TagWith("Yesterday").SingleAsync(saved => saved.Day == yesterday, ct);
        day.SetUsage(databaseBytes, neon?.ComputeSeconds, neon?.StorageBytes, awsSpend);
        await db.SaveChangesAsync(ct);

        Exception[] failures = [.. new[] { databaseFailure, neonFailure, awsFailure }.OfType<Exception>()];
        if (failures.Length > 0)
        {
            throw new AggregateException("The totals were saved, but not every usage figure could be read.", failures);
        }

        async Task<(T? Value, Exception? Failure)> TryAsync<T>(Func<CancellationToken, Task<T?>> read)
        {
            try
            {
                return (await read(ct), null);
            }
            catch (Exception exception) when (!ct.IsCancellationRequested)
            {
                return (default, exception);
            }
        }
    }

    private DateTimeOffset StartOf(DateOnly day) =>
        new(TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), _timeZone), TimeSpan.Zero);
}
