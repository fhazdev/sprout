namespace Sprout.Application.Features.Telemetry.GetReport;

/// <summary>Every time in it is local to the app owner, so none has an offset.</summary>
/// <param name="From">The first day it covers. Null if no day has been added up yet, and then only sizes are filled in.</param>
/// <param name="To">The last day it covers.</param>
public sealed record ReportResponse(
    DateOnly? From,
    DateOnly? To,
    TrafficReport Traffic,
    SpeedReport Speed,
    ErrorsReport Errors,
    QueriesReport Queries,
    DatabaseReport Database,
    AccessReport Access,
    ClientsReport Clients,
    LimitsReport Limits);

public sealed record TrafficReport(int Requests, VisitsReport Visits, IReadOnlyList<EndpointReport> TopEndpoints);

/// <summary>The newest hours, days and so on, whichever days the rest of the report covers.</summary>
public sealed record VisitsReport(
    IReadOnlyList<VisitCount> Hours,
    IReadOnlyList<VisitCount> Days,
    IReadOnlyList<VisitCount> Weeks,
    IReadOnlyList<VisitCount> Months,
    IReadOnlyList<VisitCount> Years);

/// <param name="StartsAt">When the hour, day, week, month or year began. Weeks begin on Monday.</param>
public sealed record VisitCount(DateTime StartsAt, int Count);

public sealed record EndpointReport(string Name, DurationReport Durations, int ServerErrors, double QueriesPerRequest);

/// <summary>How long something took. The percentiles are estimates.</summary>
public sealed record DurationReport(int Count, double P50, double P95, double P99, double MaxMs);

/// <param name="Overall">Null if there were no requests.</param>
/// <param name="Slowest">By 95th percentile.</param>
public sealed record SpeedReport(
    DurationReport? Overall, IReadOnlyList<EndpointReport> Slowest, IReadOnlyList<NamedDurationReport> ColdStarts);

public sealed record NamedDurationReport(string Name, DurationReport Durations);

public sealed record ErrorsReport(
    int ServerErrors,
    IReadOnlyList<DayErrors> Days,
    IReadOnlyList<EndpointReport> Endpoints,
    IReadOnlyList<RecentError> Recent);

public sealed record DayErrors(DateOnly Day, int Requests, int ServerErrors);

/// <param name="Exception">Null if the API did not log one, for example because it ran out of time.</param>
public sealed record RecentError(
    DateTime At, string Endpoint, int Status, string Code, string? Exception, string? TraceId, string? GatewayRequestId);

/// <param name="ByRowsScanned">Only queries that were measured.</param>
public sealed record QueriesReport(
    double PerRequest,
    IReadOnlyList<QueryReport> ByLongest,
    IReadOnlyList<QueryReport> ByTotalTime,
    IReadOnlyList<QueryReport> ByRowsScanned);

/// <param name="ScannedPerRow">Rows Postgres looked at for each row returned. Null if it was never measured.</param>
public sealed record QueryReport(
    string Name, int Count, int Failures, double MaxMs, double TotalMs, double? ScannedPerRow);

/// <param name="Bytes">The size now.</param>
/// <param name="FullScans">Tables that measured reads went through from start to end.</param>
/// <param name="UnusedIndexes">Indexes that no measured read used. That is a hint, not proof.</param>
public sealed record DatabaseReport(
    long Bytes,
    IReadOnlyList<DaySize> Days,
    IReadOnlyList<TableSize> LargestTables,
    IReadOnlyList<NamedCount> FullScans,
    IReadOnlyList<IndexSize> UnusedIndexes);

public sealed record DaySize(DateOnly Day, long Bytes);

public sealed record NamedCount(string Name, int Count);

/// <param name="NotSignedIn">Without a token, or with one that has expired.</param>
/// <param name="NotApproved">Signed in with Google, but not on the allowlist.</param>
/// <param name="RateLimited">Refused by API Gateway for coming too fast.</param>
public sealed record AccessReport(int NotSignedIn, int NotApproved, int RateLimited);

/// <param name="PageLoads">Null if there were none.</param>
/// <param name="AndroidVersions">By how often each was opened.</param>
public sealed record ClientsReport(
    DurationReport? PageLoads, IReadOnlyList<NamedCount> BrowserErrors, IReadOnlyList<NamedCount> AndroidVersions);

/// <summary>What was used by the last day, since the start of Neon's and AWS's own months. Null if it is unknown.</summary>
public sealed record LimitsReport(
    long? NeonComputeSeconds,
    long NeonComputeSecondsLimit,
    long? NeonStorageBytes,
    long NeonStorageBytesLimit,
    decimal? AwsSpend,
    decimal AwsSpendAlert);
