using Sprout.Domain.Telemetry;

namespace Sprout.Application.Features.Telemetry.GetReport;

internal sealed class GetReportHandler(
    IAppDbContext db, IDatabaseStats database, TelemetryCalendar calendar, ICurrentUser currentUser)
    : IQueryHandler<GetReportQuery, ReportResponse>
{
    private const string Visit = "POST /api/v1/visits";
    private const int Most = 10;
    private const int MostErrors = 20;

    // The free limits are in docs/setup/neon.md, and the alert is in docs/plan.md.
    private const long NeonComputeSecondsLimit = 100 * 60 * 60;
    private const long NeonStorageBytesLimit = 1_000_000_000;
    private const decimal AwsSpendAlert = 5;

    public async Task<ReportResponse> Handle(GetReportQuery query, CancellationToken ct = default)
    {
        if (!currentUser.IsAppOwner)
        {
            throw new ForbiddenException("Only the app owner can open the report.");
        }

        var collected = await db.TelemetryDays.TagWith("Days").AsNoTracking().OrderBy(day => day.Day).ToListAsync(ct);
        var period = Period.Of(collected, query.Days);
        var days = collected.FindAll(day => day.Day >= period?.From);
        var totals = await GetTotalsAsync(period, ct);
        var requests = totals.Where(total => total.Kind == TelemetryKind.Request).ToList();
        var endpoints = requests.GroupBy(total => total.Name).Select(Endpoint).ToList();

        return new ReportResponse(
            period?.From,
            period?.To,
            new TrafficReport(
                requests.Sum(total => total.Count),
                await GetVisitsAsync(period, ct),
                Top(endpoints, endpoint => endpoint.Durations.Count)),
            new SpeedReport(
                requests.Count == 0 ? null : Durations(requests),
                Top(endpoints, endpoint => endpoint.Durations.P95),
                [
                    .. totals.Where(total => total.Kind == TelemetryKind.ColdStart)
                        .GroupBy(total => total.Name)
                        .Select(group => new NamedDurationReport(group.Key, Durations([.. group])))
                        .OrderBy(start => start.Name, StringComparer.Ordinal),
                ]),
            new ErrorsReport(
                ServerErrors(requests),
                GetErrorsByDay(days, requests),
                Top(endpoints.Where(endpoint => endpoint.ServerErrors > 0), endpoint => endpoint.ServerErrors),
                await GetRecentErrorsAsync(period, ct)),
            await GetQueriesAsync(period, requests, ct),
            await GetDatabaseAsync(days, totals, ct),
            new AccessReport(
                requests.Where(total => total.Status == 401).Sum(total => total.Count),
                requests.Where(total => total is { Status: 403, Code: "not_approved" }).Sum(total => total.Count),
                requests.Where(total => total.Status == 429).Sum(total => total.Count)),
            GetClients(totals),
            new LimitsReport(
                days.LastOrDefault()?.NeonComputeSeconds, NeonComputeSecondsLimit,
                days.LastOrDefault()?.NeonStorageBytes, NeonStorageBytesLimit,
                days.LastOrDefault()?.AwsSpend, AwsSpendAlert));
    }

    /// <summary>Everything except queries, which have the most totals and are added up by Postgres.</summary>
    private async Task<List<TelemetryTotal>> GetTotalsAsync(Period? period, CancellationToken ct)
    {
        if (period is null)
        {
            return [];
        }

        var (from, to) = Times(period);
        return await db.TelemetryTotals
            .TagWith("Totals")
            .AsNoTracking()
            .Where(total => total.Period == TelemetryPeriod.Day && total.Kind != TelemetryKind.Query
                && total.StartsAt >= from && total.StartsAt < to)
            .ToListAsync(ct);
    }

    private async Task<VisitsReport> GetVisitsAsync(Period? period, CancellationToken ct)
    {
        if (period is null)
        {
            return new VisitsReport([], [], [], [], []);
        }

        var visits = db.TelemetryTotals
            .Where(total => total.Kind == TelemetryKind.Request && total.Name == Visit && total.Status < 400);
        var byDay = await visits
            .TagWith("VisitDays")
            .Where(total => total.Period == TelemetryPeriod.Day)
            .Select(total => new { total.StartsAt, total.Count })
            .ToListAsync(ct);
        var buckets = new VisitBuckets(
            byDay.GroupBy(total => calendar.DayOf(total.StartsAt))
                .ToDictionary(group => group.Key, group => group.Sum(total => total.Count)),
            period.First,
            period.To);

        var twoDays = calendar.StartOf(period.To == period.First ? period.To : period.To.AddDays(-1));
        var end = calendar.StartOf(period.To.AddDays(1));
        var byHour = (await visits
                .TagWith("VisitHours")
                .Where(total => total.Period == TelemetryPeriod.Hour && total.StartsAt >= twoDays && total.StartsAt < end)
                .Select(total => new { total.StartsAt, total.Count })
                .ToListAsync(ct))
            .ToLookup(total => total.StartsAt, total => total.Count);
        var hours = Enumerable.Range(0, (int)(end - twoDays).TotalHours)
            .Select(hour => twoDays.AddHours(hour))
            .Select(hour => new VisitCount(calendar.LocalTime(hour), byHour[hour].Sum()));

        return new VisitsReport([.. hours], buckets.Days(30), buckets.Weeks(26), buckets.Months(12), buckets.Years());
    }

    private List<DayErrors> GetErrorsByDay(List<TelemetryDay> days, List<TelemetryTotal> requests)
    {
        var byDay = requests.ToLookup(total => calendar.DayOf(total.StartsAt));
        return days.ConvertAll(day => new DayErrors(
            day.Day, byDay[day.Day].Sum(total => total.Count), ServerErrors(byDay[day.Day])));
    }

    private async Task<List<RecentError>> GetRecentErrorsAsync(Period? period, CancellationToken ct)
    {
        if (period is null)
        {
            return [];
        }

        var (from, to) = Times(period);
        var errors = await db.TelemetryErrors
            .TagWith("Errors")
            .AsNoTracking()
            .Where(error => error.At >= from && error.At < to)
            .OrderByDescending(error => error.At)
            .Take(MostErrors)
            .ToListAsync(ct);
        return errors.ConvertAll(error => new RecentError(
            calendar.LocalTime(error.At), error.Endpoint, error.Status, error.Code, error.Exception, error.TraceId,
            error.GatewayRequestId));
    }

    private async Task<QueriesReport> GetQueriesAsync(
        Period? period, List<TelemetryTotal> requests, CancellationToken ct)
    {
        if (period is null)
        {
            return new QueriesReport(0, [], [], []);
        }

        var (from, to) = Times(period);
        var groups = await db.TelemetryTotals
            .TagWith("Queries")
            .Where(total => total.Period == TelemetryPeriod.Day && total.Kind == TelemetryKind.Query
                && total.StartsAt >= from && total.StartsAt < to)
            .GroupBy(total => total.Name)
            .Select(group => new
            {
                Name = group.Key,
                Count = group.Sum(total => total.Count),
                Failures = group.Sum(total => total.Code == "" ? 0 : total.Count),
                MaxMs = group.Max(total => total.MaxMs),
                TotalMs = group.Sum(total => total.TotalMs),
                MeasuredRows = group.Sum(total => total.MeasuredRows),
                ScannedRows = group.Sum(total => total.ScannedRows),
            })
            .ToListAsync(ct);
        var queries = groups.ConvertAll(group => new QueryReport(
            group.Name, group.Count, group.Failures, group.MaxMs, Round(group.TotalMs),
            // A read that found nothing can still have looked at many rows.
            group.ScannedRows == 0 ? null : Round((double)group.ScannedRows / Math.Max(group.MeasuredRows, 1))));

        return new QueriesReport(
            QueriesPerRequest(requests),
            Top(queries, query => query.MaxMs),
            Top(queries, query => query.TotalMs),
            Top(queries.Where(query => query.ScannedPerRow is not null), query => query.ScannedPerRow!.Value));
    }

    private async Task<DatabaseReport> GetDatabaseAsync(
        List<TelemetryDay> days, List<TelemetryTotal> totals, CancellationToken ct)
    {
        var used = Counts(totals, TelemetryKind.Index).Select(index => index.Name).ToHashSet();
        var indexes = await database.GetIndexesAsync(ct);
        return new DatabaseReport(
            await database.GetBytesAsync(ct),
            [.. days.Where(day => day.DatabaseBytes is not null).Select(day => new DaySize(day.Day, day.DatabaseBytes!.Value))],
            [.. (await database.GetTablesAsync(ct)).Take(Most)],
            // Asking Postgres about sizes, as this report does, reads its own tables, which are none of ours.
            Top(
                Counts(totals, TelemetryKind.FullScan)
                    .Where(table => !table.Name.StartsWith("pg_", StringComparison.Ordinal)),
                table => table.Count),
            // Without any measured reads, every index would look unused.
            used.Count == 0 ? [] : indexes.FindAll(index => !used.Contains(index.Name)));
    }

    private static ClientsReport GetClients(List<TelemetryTotal> totals)
    {
        var pageLoads = totals.FindAll(total => total.Kind == TelemetryKind.PageLoad);
        const string android = "android/";
        return new ClientsReport(
            pageLoads.Count == 0 ? null : Durations(pageLoads),
            Top(Counts(totals, TelemetryKind.BrowserError), error => error.Count),
            Top(
                Counts(totals, TelemetryKind.Client)
                    .Where(client => client.Name.StartsWith(android, StringComparison.Ordinal))
                    .Select(client => client with { Name = client.Name[android.Length..] }),
                client => client.Count));
    }

    private static EndpointReport Endpoint(IGrouping<string, TelemetryTotal> totals) =>
        new(totals.Key, Durations([.. totals]), ServerErrors(totals), QueriesPerRequest([.. totals]));

    private static DurationReport Durations(IReadOnlyCollection<TelemetryTotal> totals)
    {
        var percentiles = TelemetryTotal.Percentiles(totals, [0.5, 0.95, 0.99]);
        return new DurationReport(
            totals.Sum(total => total.Count), Round(percentiles[0]), Round(percentiles[1]), Round(percentiles[2]),
            totals.Max(total => total.MaxMs));
    }

    private static int ServerErrors(IEnumerable<TelemetryTotal> requests) =>
        requests.Where(total => total.Status >= 500).Sum(total => total.Count);

    private static double QueriesPerRequest(IReadOnlyCollection<TelemetryTotal> requests) =>
        requests.Count == 0 ? 0 : Round((double)requests.Sum(total => total.Queries) / requests.Sum(total => total.Count));

    private static IEnumerable<NamedCount> Counts(IEnumerable<TelemetryTotal> totals, TelemetryKind kind) =>
        totals.Where(total => total.Kind == kind)
            .GroupBy(total => total.Name)
            .Select(group => new NamedCount(group.Key, group.Sum(total => total.Count)));

    private static List<T> Top<T>(IEnumerable<T> all, Func<T, double> by) => [.. all.OrderByDescending(by).Take(Most)];

    private static double Round(double number) => Math.Round(number, 1);

    private (DateTimeOffset From, DateTimeOffset To) Times(Period period) =>
        (calendar.StartOf(period.From), calendar.StartOf(period.To.AddDays(1)));

    /// <param name="First">The first day that was ever added up.</param>
    private sealed record Period(DateOnly First, DateOnly From, DateOnly To)
    {
        /// <summary>The longest that anyone can ask for.</summary>
        private const int MaxDays = 366;

        /// <returns>Null if no day has been added up yet.</returns>
        public static Period? Of(List<TelemetryDay> collected, int days)
        {
            if (collected.Count == 0)
            {
                return null;
            }

            var (first, last) = (collected[0].Day, collected[^1].Day);
            var from = last.AddDays(1 - Math.Clamp(days, 1, MaxDays));
            return new Period(first, from < first ? first : from, last);
        }
    }
}
