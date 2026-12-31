namespace Sprout.Application.Features.Telemetry.GetReport;

/// <summary>Adds up visits by day, week, month and year. Those without any visits are included, with a count of 0.</summary>
internal sealed class VisitBuckets(IReadOnlyDictionary<DateOnly, int> visits, DateOnly first, DateOnly last)
{
    public List<VisitCount> Days(int most) => Group(day => day, most);

    public List<VisitCount> Weeks(int most) => Group(day => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)), most);

    public List<VisitCount> Months(int most) => Group(day => new DateOnly(day.Year, day.Month, 1), most);

    public List<VisitCount> Years() => Group(day => new DateOnly(day.Year, 1, 1), int.MaxValue);

    private List<VisitCount> Group(Func<DateOnly, DateOnly> startOf, int most) =>
    [
        .. Enumerable.Range(0, last.DayNumber - first.DayNumber + 1)
            .Select(first.AddDays)
            .GroupBy(startOf, visits.GetValueOrDefault)
            .Select(group => new VisitCount(group.Key.ToDateTime(TimeOnly.MinValue), group.Sum()))
            .TakeLast(most),
    ];
}
