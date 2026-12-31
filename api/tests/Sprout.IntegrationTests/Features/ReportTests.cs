using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Sprout.Application.Features.Telemetry.GetReport;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

/// <summary>
/// The daily job adds up the log lines, and then the API reports on them from the same database. The job's clock is at
/// 09:00 on 10 March, so the last full day is 9 March, a Tuesday.
/// </summary>
public sealed class ReportTests(SproutApi api) : IAsyncLifetime
{
    private TelemetryJobHost _job = null!;
    private WebApplicationFactory<Program> _reports = null!;

    public async ValueTask InitializeAsync()
    {
        _job = await TelemetryJobHost.StartAsync(api);
        _reports = api.WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:Sprout", _job.ConnectionString)
            .UseSetting("TelemetryJob:TimeZone", "America/Phoenix"));
        _job.Configuration["TelemetryJob:TimeZone"] = "America/Phoenix";
    }

    public async ValueTask DisposeAsync()
    {
        await _reports.DisposeAsync();
        await _job.DisposeAsync();
    }

    [Fact]
    public async Task Only_the_app_owner_can_open_it()
    {
        var maya = await api.NewMemberAsync();
        await maya.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "forbidden", HttpMethod.Get, "report");

        var stranger = api.NewPerson();
        await stranger.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", HttpMethod.Get, "report");
        stranger.UseToken(null);
        await stranger.ShouldBeRefusedAsync(HttpStatusCode.Unauthorized, "not_signed_in", HttpMethod.Get, "report");
    }

    [Fact]
    public async Task Before_the_first_day_is_added_up_it_only_has_sizes()
    {
        var report = await GetReportAsync();

        (report.From, report.To, report.Traffic.Requests, report.Speed.Overall).ShouldBe((null, null, 0, null));
        report.Traffic.Visits.Hours.ShouldBeEmpty();
        report.Limits.ShouldBe(new LimitsReport(null, 360_000, null, 1_000_000_000, null, 5));
        report.Database.Bytes.ShouldBeGreaterThan(1_000_000);
        report.Database.LargestTables.Count.ShouldBe(10);
        report.Database.LargestTables.ShouldBe(report.Database.LargestTables.OrderByDescending(table => table.Bytes));
        report.Database.UnusedIndexes.ShouldBeEmpty();
    }

    [Fact]
    public async Task Visits_are_counted_by_the_owners_own_hours_days_weeks_months_and_years()
    {
        // 07:00 UTC is midnight in Phoenix. The first day that the job can still read all of is 4 March.
        _job.CloudWatch.AddApi("2027-03-07T07:00", Visit(), Visit());
        _job.CloudWatch.AddApi("2027-03-08T06:59", Visit());
        _job.CloudWatch.AddApi("2027-03-08T07:00", Visit());
        _job.CloudWatch.AddApi("2027-03-10T06:30", Visit(), Visit(status: 429));

        var visits = (await RunAndReportAsync()).Traffic.Visits;

        visits.Hours.Count.ShouldBe(48);
        visits.Hours.Where(hour => hour.Count > 0).ShouldBe(
            [new(new(2027, 3, 8, 0, 0, 0), 1), new(new(2027, 3, 9, 23, 0, 0), 1)]);
        visits.Days.Select(day => (day.StartsAt.Day, day.Count)).ShouldBe([(4, 0), (5, 0), (6, 0), (7, 3), (8, 1), (9, 1)]);

        // 1 and 8 March were Mondays.
        visits.Weeks.ShouldBe([new(new(2027, 3, 1), 3), new(new(2027, 3, 8), 2)]);
        visits.Months.ShouldBe([new(new(2027, 3, 1), 5)]);
        visits.Years.ShouldBe([new(new(2027, 1, 1), 5)]);
    }

    [Fact]
    public async Task Requests_are_reported_by_endpoint_with_their_speed_and_errors()
    {
        _job.CloudWatch.AddApi(
            "2027-03-08T12:00",
            Request("GET", "/api/v1/lists", ms: 10, trace: "a"),
            Request("GET", "/api/v1/lists", ms: 10),
            Request("GET", "/api/v1/lists", ms: 10),
            """{"@tr":"a","Query":"GetLists.Lists","Rows":2,"Ms":4}""",
            """{"@tr":"a","Query":"GetLists.Items","Rows":2,"Ms":4}""",
            """{"@tr":"a","Query":"GetLists.Members","Rows":2,"Ms":4}""");
        _job.CloudWatch.AddApi(
            "2027-03-09T12:00",
            Request("POST", "/api/v1/lists", ms: 900, status: 500, code: "server_error", trace: "b"),
            """{"@tr":"b","Exception":"System.InvalidOperationException\n   at Sprout"}""",
            Request("POST", "/api/v1/sign-in", ms: 20, status: 403, code: "not_approved"),
            "REPORT RequestId: 1\tDuration: 9.10 ms\tInit Duration: 800 ms\t\n",
            """{"ConnectMs":450}""");
        _job.CloudWatch.AddGateway(
            "2027-03-09T12:00", Gateway(401, "UNAUTHORIZED"), Gateway(401, "UNAUTHORIZED"), Gateway(429, "THROTTLED"));

        var report = await RunAndReportAsync();

        report.Traffic.Requests.ShouldBe(8);
        var lists = report.Traffic.TopEndpoints[0];
        (lists.Name, lists.Durations.Count, lists.QueriesPerRequest, lists.ServerErrors).ShouldBe(("GET /api/v1/lists", 3, 1, 0));
        report.Queries.PerRequest.ShouldBe(0.4);

        var slowest = report.Speed.Slowest[0];
        (slowest.Name, slowest.Durations.MaxMs).ShouldBe(("POST /api/v1/lists", 900));
        report.Speed.Overall!.P50.ShouldBeInRange(5, 10);
        report.Speed.Overall.P99.ShouldBeInRange(750, 900);
        report.Speed.ColdStarts.Select(start => (start.Name, start.Durations.MaxMs)).ShouldBe([("Lambda", 800), ("Neon", 450)]);

        report.Errors.ServerErrors.ShouldBe(1);
        report.Errors.Endpoints.ShouldHaveSingleItem().Name.ShouldBe("POST /api/v1/lists");
        report.Errors.Days.TakeLast(2).ShouldBe([new(new(2027, 3, 8), 3, 0), new(new(2027, 3, 9), 5, 1)]);
        report.Errors.Recent.ShouldBe(
        [
            new(new(2027, 3, 9, 5, 0, 0), "POST /api/v1/lists", 500, "server_error", "System.InvalidOperationException", "b", null),
        ]);
        report.Access.ShouldBe(new AccessReport(2, 1, 1));
    }

    [Fact]
    public async Task Queries_are_ranked_in_three_ways()
    {
        _job.CloudWatch.AddApi(
            "2027-03-08T12:00",
            Query("Often", ms: 30), Query("Often", ms: 30), Query("Often", ms: 30),
            Query("Wasteful", ms: 5, rows: 2, scanned: 500),
            Query("Finds.Nothing", ms: 1, rows: 0, scanned: 40));
        _job.CloudWatch.AddApi(
            "2027-03-09T12:00",
            Query("Slow", ms: 80, rows: 10, scanned: 10),
            """{"Query":"Slow","Error":"57014","Ms":3}""");

        var queries = (await RunAndReportAsync()).Queries;

        queries.ByLongest.Select(query => query.Name).ShouldBe(["Slow", "Often", "Wasteful", "Finds.Nothing"]);
        queries.ByTotalTime.Select(query => (query.Name, query.TotalMs)).Take(2).ShouldBe([("Often", 90), ("Slow", 83)]);
        queries.ByRowsScanned.Select(query => (query.Name, query.ScannedPerRow))
            .ShouldBe([("Wasteful", 250), ("Finds.Nothing", 40), ("Slow", 1)]);
        (queries.ByLongest[0].Count, queries.ByLongest[0].Failures).ShouldBe((2, 1));
    }

    [Fact]
    public async Task The_database_clients_and_limits_are_reported()
    {
        _job.CloudWatch.AddApi(
            "2027-03-09T12:00",
            """{"Query":"GetList.Items","Rows":1,"Ms":3,"Scanned":9,"Indexes":["ix_todo_items_todo_list_id"],"FullScans":["categories"]}""",
            """{"Query":"GetReport.TableSizes","Rows":1,"Ms":3,"Scanned":9,"Indexes":[],"FullScans":["pg_class"]}""",
            """{"PageLoadMs":640}""",
            """{"PageLoadMs":1200}""",
            """{"BrowserError":"TypeError","Place":"index.js:1:2"}""",
            """{"Method":"POST","Route":"/api/v1/sign-in","Status":200,"Ms":2,"Client":"android/1.4.0"}""",
            """{"Method":"POST","Route":"/api/v1/sign-in","Status":200,"Ms":2,"Client":"web/1.4.0"}""");

        var report = await RunAndReportAsync();

        report.Database.Days.ShouldHaveSingleItem().Day.ShouldBe(new(2027, 3, 9));
        report.Database.FullScans.ShouldBe([new("categories", 1)]);
        var unused = report.Database.UnusedIndexes.Select(index => index.Name).ToList();
        unused.ShouldNotBeEmpty();
        unused.ShouldNotContain("ix_todo_items_todo_list_id");
        unused.ShouldNotContain(name => name.StartsWith("pk_"));

        (report.Clients.PageLoads!.Count, report.Clients.PageLoads.MaxMs).ShouldBe((2, 1200));
        report.Clients.BrowserErrors.ShouldBe([new("TypeError", 1)]);
        report.Clients.AndroidVersions.ShouldBe([new("1.4.0", 1)]);
        report.Limits.ShouldBe(new LimitsReport(7200, 360_000, 31457280, 1_000_000_000, 0.42m, 5));
    }

    [Fact]
    public async Task It_covers_the_days_that_were_asked_for()
    {
        _job.CloudWatch.AddApi("2027-03-07T12:00", Request("GET", "/api/v1/lists", ms: 10));
        _job.CloudWatch.AddApi("2027-03-09T12:00", Request("GET", "/api/v1/lists", ms: 10));
        await _job.RunAsync();

        var twoDays = await GetReportAsync(days: 2);
        (twoDays.From, twoDays.To, twoDays.Traffic.Requests).ShouldBe((new(2027, 3, 8), new(2027, 3, 9), 1));

        // It starts with the first day there is, and copes with any number.
        var everything = await GetReportAsync(days: int.MaxValue);
        (everything.From, everything.Traffic.Requests).ShouldBe((new(2027, 3, 4), 2));
        (await GetReportAsync(days: -1)).From.ShouldBe(new(2027, 3, 9));
    }

    private async Task<ReportResponse> RunAndReportAsync()
    {
        await _job.RunAsync();
        return await GetReportAsync();
    }

    private async Task<ReportResponse> GetReportAsync(int days = 30)
    {
        // Makes sure that the sign-in stand-in knows the owner.
        var known = await api.GetAppOwnerAsync();
        var owner = new Person(_reports.CreateClient(), known.SignInId, known.Email);
        owner.UseToken(SignInProvider.TokenFor(known.SignInId));
        await owner.SignInAsync();
        return await owner.GetAsync<ReportResponse>($"report?days={days}");
    }

    private static string Visit(int status = 204) => Request("POST", "/api/v1/visits", ms: 2, status);

    private static string Request(
        string method, string route, int ms, int status = 200, string? code = null, string? trace = null) =>
        $$"""{"Method":"{{method}}","Route":"{{route}}","Status":{{status}},"Ms":{{ms}}{{Field("Code", code)}}{{Field("@tr", trace)}}}""";

    private static string Field(string name, string? value) => value is null ? "" : $",\"{name}\":\"{value}\"";

    private static string Query(string name, int ms, int rows = 1, int? scanned = null) =>
        $$"""{"Query":"{{name}}","Rows":{{rows}},"Ms":{{ms}}{{(scanned is null ? "" : $",\"Scanned\":{scanned}")}}}""";

    private static string Gateway(int status, string refusal) =>
        $$"""{"requestId":"{{Guid.NewGuid()}}","method":"GET","route":"ANY /api/{proxy+}","status":"{{status}}","ms":"1","refusal":"{{refusal}}","gatewayError":"-"}""";
}
