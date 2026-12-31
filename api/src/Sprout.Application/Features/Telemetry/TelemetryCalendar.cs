using Microsoft.Extensions.Options;

namespace Sprout.Application.Features.Telemetry;

/// <summary>Turns times into the days that telemetry is saved by, and back.</summary>
internal sealed class TelemetryCalendar(IOptions<TelemetryJobOptions> options)
{
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    public DateTimeOffset StartOf(DateOnly day) =>
        new(TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), _timeZone), TimeSpan.Zero);

    /// <summary>What a clock on the wall would say.</summary>
    public DateTime LocalTime(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, _timeZone).DateTime;

    public DateOnly DayOf(DateTimeOffset time) => DateOnly.FromDateTime(LocalTime(time));
}
