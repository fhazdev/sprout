using System.Net;
using Amazon.CloudWatchLogs;
using Microsoft.EntityFrameworkCore;
using Sprout.Domain.Telemetry;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

/// <summary>The clock is at 09:00 on 10 March, so 9 March is the last full day, and logs go back to 4 March.</summary>
public sealed class CollectTelemetryTests(SproutApi api) : IAsyncLifetime
{
    private TelemetryJobHost _job = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _job = await TelemetryJobHost.StartAsync(api);

    public ValueTask DisposeAsync() => _job.DisposeAsync();

    [Fact]
    public async Task What_the_API_really_logs_is_added_up()
    {
        var maya = await api.NewMemberAsync();
        maya.UseClient("web/1.4.0");
        var list = await maya.CreateListAsync();
        await maya.AddItemAsync(list, "Milk");
        var before = (await api.Logs.ForAsync(maya)).Count;
        await maya.GetListAsync(list);
        _job.CloudWatch.AddApi(
            "2027-03-09T10:15", [.. (await api.Logs.ForAsync(maya)).Skip(before).Select(LogCapture.ToJson)]);

        await _job.RunAsync();

        var totals = await TotalsAsync();
        var request = totals.Single(total => total.Kind == TelemetryKind.Request);
        (request.Name, request.Status, request.Code, request.Count, request.Queries)
            .ShouldBe(("GET /api/v1/lists/{listId:guid}", 200, "", 1, 4));
        request.TotalMs.ShouldBeGreaterThan(0);

        var items = totals.Single(total => total.Name == "GetList.Items");
        (items.Kind, items.Count, items.Rows, items.MeasuredRows).ShouldBe((TelemetryKind.Query, 1, 1, 1));
        items.ScannedRows.ShouldBeGreaterThanOrEqualTo(1);
        totals.ShouldContain(total => total.Kind == TelemetryKind.Index || total.Kind == TelemetryKind.FullScan);

        // Tests count every connection as slow.
        totals.ShouldContain(total => total.Kind == TelemetryKind.ColdStart && total.Name == "Neon");
    }

    [Fact]
    public async Task An_error_the_API_really_logs_is_saved_with_its_trace_but_not_its_message()
    {
        var maya = await api.NewMemberAsync();
        api.BeforeSave.Once(
            db => db.ChangeTracker.Entries<Domain.ListTypes.ListType>().Any(entry => entry.Entity.Name == "Telemetry type"),
            () => throw new InvalidOperationException("Private"));
        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.InternalServerError, "server_error", HttpMethod.Post, "list-types", new { name = "Telemetry type" });
        _job.CloudWatch.AddApi("2027-03-09T10:15", [.. (await api.Logs.ForAsync(maya)).Select(LogCapture.ToJson)]);

        await _job.RunAsync();

        var error = (await _job.ReadAsync(db => db.TelemetryErrors.ToListAsync(Ct))).ShouldHaveSingleItem();
        (error.Endpoint, error.Status, error.Code, error.TraceId, error.At)
            .ShouldBe(("POST /api/v1/list-types", 500, "server_error", maya.TraceId.ToString(), At("2027-03-09T10:15")));
        error.Exception.ShouldBe("System.InvalidOperationException");
    }

    [Fact]
    public async Task Page_loads_and_browser_errors_the_API_really_logs_are_counted()
    {
        var visitor = api.NewPerson();
        await visitor.SendAsync(HttpMethod.Post, "page-loads", new { ms = 640 });
        await visitor.SendAsync(HttpMethod.Post, "browser-errors", new { type = "TypeError", place = "index.js:1:2" });
        _job.CloudWatch.AddApi("2027-03-09T10:15", [.. (await api.Logs.ForAsync(visitor)).Select(LogCapture.ToJson)]);

        await _job.RunAsync();

        (await TotalsAsync()).Where(total => total.Kind != TelemetryKind.Request)
            .Select(total => (total.Kind, total.Name, total.Count, total.TotalMs))
            .ShouldBe([(TelemetryKind.PageLoad, "web", 1, 640), (TelemetryKind.BrowserError, "TypeError", 1, 0)]);
    }

    [Fact]
    public async Task Each_hour_and_day_has_its_own_total()
    {
        _job.CloudWatch.AddApi("2027-03-08T23:59:59.999", Visit(ms: 4));
        _job.CloudWatch.AddApi("2027-03-09T00:00", Visit(ms: 1));
        _job.CloudWatch.AddApi("2027-03-09T10:10", Visit(ms: 2), Visit(ms: 40_000));
        _job.CloudWatch.AddApi("2027-03-10T00:00", Visit(ms: 8));

        await _job.RunAsync();

        (await TotalsAsync(TelemetryPeriod.Hour)).Select(total => (total.StartsAt, total.Count, total.TotalMs)).ShouldBe(
        [
            (At("2027-03-08T23:00"), 1, 4),
            (At("2027-03-09T00:00"), 1, 1),
            (At("2027-03-09T10:00"), 2, 40_002),
        ]);
        var days = await TotalsAsync();
        days.Select(total => (total.StartsAt, total.Count, total.TotalMs, total.MaxMs)).ShouldBe(
        [
            (At("2027-03-08T00:00"), 1, 4, 4),
            (At("2027-03-09T00:00"), 3, 40_003, 40_000),
        ]);

        // Up to 1 ms, up to 2 ms, and longer than every limit.
        (days[1].Durations[0], days[1].Durations[1], days[1].Durations[^1], days[1].Durations.Sum()).ShouldBe((1, 1, 1, 3));
    }

    [Theory]
    [InlineData("America/Phoenix", "2027-03-14T07:00", "2027-03-15T07:00")]
    [InlineData("America/New_York", "2027-03-14T05:00", "2027-03-15T04:00")] // The clocks change, so it has 23 hours.
    public async Task Days_begin_at_midnight_in_the_jobs_time_zone(string timeZone, string start, string end)
    {
        _job.Configuration["TelemetryJob:TimeZone"] = timeZone;
        _job.CloudWatch.AddApi(start, Visit());
        _job.CloudWatch.AddApi(At(end).AddMilliseconds(-1).ToString("O"), Visit());
        _job.CloudWatch.AddApi(end, Visit());

        // The day is not over yet, although it is in UTC.
        _job.Clock.Now = At(end).AddMinutes(-1);
        await _job.RunAsync();
        (await DaysAsync())[^1].ShouldBe("2027-03-13");

        _job.Clock.Now = At(end);
        await _job.RunAsync();

        (await DaysAsync())[^1].ShouldBe("2027-03-14");
        (await TotalsAsync()).Select(total => (total.StartsAt, total.Count)).ShouldBe([(At(start), 2)]);
        (await TotalsAsync(TelemetryPeriod.Hour)).Select(total => (total.StartsAt, total.Count))
            .ShouldBe([(At(start), 1), (At(end).AddHours(-1), 1)]);
    }

    [Fact]
    public async Task Queries_that_were_not_measured_are_left_out_of_the_rows_to_compare()
    {
        _job.CloudWatch.AddApi(
            "2027-03-09T10:00",
            """{"@tr":"a","Query":"GetList.Items","Rows":10,"Ms":3}""",
            """{"@tr":"b","Query":"GetList.Items","Rows":2,"Ms":5,"Scanned":50,"Indexes":["ix_a"],"FullScans":["lists"]}""",
            """{"@tr":"c","Query":"GetList.Items","Error":"57014","Ms":9}""",
            """{"@tr":"d","MeasuredQuery":"GetList.Items","MeasureError":"22012"}""");

        await _job.RunAsync();

        (await TotalsAsync()).Select(total => (total.Kind, total.Name, total.Code, total.Count, total.Rows, total.MeasuredRows, total.ScannedRows))
            .ShouldBe(
            [
                (TelemetryKind.Query, "GetList.Items", "", 2, 12, 2, 50),
                (TelemetryKind.Query, "GetList.Items", "57014", 1, 0, 0, 0),
                (TelemetryKind.FullScan, "lists", "", 1, 0, 0, 0),
                (TelemetryKind.Index, "ix_a", "", 1, 0, 0, 0),
            ]);
    }

    [Fact]
    public async Task Requests_that_never_reached_the_API_come_from_the_gateway()
    {
        _job.CloudWatch.AddApi(
            "2027-03-09T10:00",
            """{"Method":"GET","Route":"/api/v1/lists","Status":403,"Ms":2,"Code":"not_approved","GatewayRequestId":"one"}""");
        _job.CloudWatch.AddGateway(
            "2027-03-09T10:00",
            Gateway("one", "ANY /api/{proxy+}", 403),
            Gateway("two", "ANY /api/{proxy+}", 401, "UNAUTHORIZED"),
            Gateway("three", "POST /api/v1/visits", 429, "THROTTLED"),
            Gateway("four", "ANY /api/{proxy+}", 503),
            Gateway("five", "-", 404),
            // Its line from the API can be in the next day.
            Gateway("six", "ANY /api/{proxy+}", 200));

        await _job.RunAsync();

        (await TotalsAsync()).Select(total => (total.Name, total.Status, total.Code)).ShouldBe(
        [
            ("ANY /api/{proxy+}", 401, "unauthorized"),
            ("ANY /api/{proxy+}", 503, "no_answer"),
            ("GET /api/v1/lists", 403, "not_approved"),
            ("POST /api/v1/visits", 429, "throttled"),
            ("unknown", 404, "no_answer"),
        ], ignoreOrder: true);
        var error = (await _job.ReadAsync(db => db.TelemetryErrors.ToListAsync(Ct))).ShouldHaveSingleItem();
        (error.Status, error.TraceId, error.GatewayRequestId).ShouldBe((503, null, "four"));
    }

    [Fact]
    public async Task App_versions_are_only_counted_when_an_approved_person_opens_the_app()
    {
        _job.CloudWatch.AddApi(
            "2027-03-09T10:00",
            """{"Method":"POST","Route":"/api/v1/sign-in","Status":200,"Ms":2,"Client":"android/1.4.0"}""",
            """{"Method":"POST","Route":"/api/v1/sign-in","Status":403,"Ms":2,"Client":"android/9.9.1"}""",
            """{"Method":"POST","Route":"/api/v1/visits","Status":204,"Ms":2,"Client":"web/9.9.2"}""");

        await _job.RunAsync();

        (await TotalsAsync()).Where(total => total.Kind == TelemetryKind.Client).Select(total => total.Name)
            .ShouldBe(["android/1.4.0"]);
    }

    [Fact]
    public async Task Lambdas_own_lines_count_cold_starts_and_a_broken_line_is_skipped()
    {
        _job.CloudWatch.AddApi(
            "2027-03-09T10:00",
            "START RequestId: 1 Version: $LATEST",
            "REPORT RequestId: 1\tDuration: 9.10 ms\tBilled Duration: 900 ms\tMemory Size: 1024 MB\tInit Duration: 812.34 ms\t\n",
            "REPORT RequestId: 2\tDuration: 9.10 ms\tBilled Duration: 10 ms\tMemory Size: 1024 MB\t\n",
            """{"Method":"GET","Route":"/api""",
            """{"Query":5}""");

        await _job.RunAsync();

        var total = (await TotalsAsync()).ShouldHaveSingleItem();
        (total.Kind, total.Name, total.Count, total.TotalMs).ShouldBe((TelemetryKind.ColdStart, "Lambda", 1, 812.34));
        _job.Warnings.Messages.ShouldBe(["2 log lines on 2027-03-09 could not be read"]);
    }

    [Fact]
    public async Task A_line_AWS_writes_to_the_gateways_log_is_not_a_broken_one()
    {
        _job.CloudWatch.AddGateway(
            "2027-03-09T10:00",
            "Permissions are set correctly to allow AWS CloudWatch Logs to write into your logs while creating a subscription.");

        await _job.RunAsync();

        (await TotalsAsync()).ShouldBeEmpty();
        _job.Warnings.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_day_is_added_up_once_and_missing_days_are_filled_in()
    {
        _job.CloudWatch.AddApi("2027-03-05T10:00", Visit());
        _job.CloudWatch.AddApi("2027-03-09T10:00", Visit());
        await _job.RunAsync();
        await _job.RunAsync();
        (await DaysAsync()).ShouldBe(["2027-03-04", "2027-03-05", "2027-03-06", "2027-03-07", "2027-03-08", "2027-03-09"]);
        (await TotalsAsync()).Sum(total => total.Count).ShouldBe(2);

        // It did not run for a day.
        _job.CloudWatch.AddApi("2027-03-10T10:00", Visit());
        _job.CloudWatch.AddApi("2027-03-11T10:00", Visit());
        _job.Clock.Now = At("2027-03-12T09:00");
        _job.CloudWatch.Requests.Clear();
        await _job.RunAsync();

        (await DaysAsync()).Skip(6).ShouldBe(["2027-03-10", "2027-03-11"]);
        (await TotalsAsync()).Sum(total => total.Count).ShouldBe(4);
        _job.CloudWatch.Requests.ShouldAllBe(request => request.StartTime >= At("2027-03-10T00:00").ToUnixTimeMilliseconds());
    }

    [Fact]
    public async Task Days_before_a_failure_are_kept_and_the_rest_are_tried_again()
    {
        _job.CloudWatch.AddApi("2027-03-05T10:00", Visit());
        _job.CloudWatch.AddApi("2027-03-07T10:00", Visit());
        _job.CloudWatch.FailsFrom = At("2027-03-07T00:00");

        await Should.ThrowAsync<AmazonCloudWatchLogsException>(_job.RunAsync);
        (await DaysAsync()).ShouldBe(["2027-03-04", "2027-03-05", "2027-03-06"]);

        _job.CloudWatch.FailsFrom = null;
        await _job.RunAsync();
        (await DaysAsync()).Count.ShouldBe(6);
        (await TotalsAsync()).Sum(total => total.Count).ShouldBe(2);
    }

    [Fact]
    public async Task Hours_and_errors_are_deleted_after_90_days_and_days_are_kept()
    {
        _job.CloudWatch.AddApi("2027-03-09T10:00", Visit(status: 500));
        await _job.RunAsync();

        _job.Clock.Now = At("2027-06-07T09:00"); // 90 days later
        await _job.RunAsync();
        (await TotalsAsync(TelemetryPeriod.Hour)).Count.ShouldBe(1);

        _job.Clock.Now = At("2027-06-08T09:00");
        await _job.RunAsync();
        (await TotalsAsync(TelemetryPeriod.Hour)).ShouldBeEmpty();
        (await _job.ReadAsync(db => db.TelemetryErrors.CountAsync(Ct))).ShouldBe(0);
        (await TotalsAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_day_full_of_errors_keeps_the_newest_100()
    {
        _job.CloudWatch.AddApi("2027-03-09T10:00", [.. Enumerable.Repeat(Visit(status: 500), 80)]);
        _job.CloudWatch.AddApi("2027-03-09T11:00", [.. Enumerable.Repeat(Visit(status: 500), 80)]);

        await _job.RunAsync();

        var errors = await _job.ReadAsync(db => db.TelemetryErrors.ToListAsync(Ct));
        errors.Count.ShouldBe(100);
        errors.Count(error => error.At == At("2027-03-09T11:00")).ShouldBe(80);
        (await TotalsAsync()).Single().Count.ShouldBe(160);
    }

    [Fact]
    public async Task Usage_is_saved_with_the_last_full_day()
    {
        await _job.RunAsync();

        var days = await _job.ReadAsync(db => db.TelemetryDays.OrderBy(day => day.Day).ToListAsync(Ct));
        var last = days[^1];
        (last.NeonComputeSeconds, last.NeonStorageBytes, last.AwsSpend).ShouldBe((7200, 31457280, 0.42m));
        last.DatabaseBytes!.Value.ShouldBeGreaterThan(1_000_000);
        days.Take(5).ShouldAllBe(day => day.DatabaseBytes == null && day.AwsSpend == null);
    }

    [Fact]
    public async Task Usage_that_cannot_be_read_fails_the_job_but_keeps_everything_else()
    {
        await _job.RunAsync();
        _job.Neon.Status = HttpStatusCode.Unauthorized;
        _job.Budgets.Spend = 0.5m;

        var error = await Should.ThrowAsync<AggregateException>(_job.RunAsync);

        error.InnerExceptions.ShouldHaveSingleItem().ShouldBeOfType<HttpRequestException>();
        error.ToString().ShouldNotContain("test-key");
        var last = await _job.ReadAsync(db => db.TelemetryDays.OrderBy(day => day.Day).LastAsync(Ct));
        (last.NeonComputeSeconds, last.AwsSpend).ShouldBe((7200, 0.5m));
    }

    [Fact]
    public async Task Neon_and_the_budget_are_skipped_until_they_are_set_up()
    {
        _job.Configuration["Neon:ApiKey"] = "";
        _job.Configuration["TelemetryJob:Budget"] = "";

        await _job.RunAsync();

        _job.Neon.Requests.ShouldBe(0);
        var last = await _job.ReadAsync(db => db.TelemetryDays.OrderBy(day => day.Day).LastAsync(Ct));
        (last.NeonComputeSeconds, last.AwsSpend).ShouldBe((null, null));
        last.DatabaseBytes.ShouldNotBeNull();
    }

    private static DateTimeOffset At(string time) => TelemetryJobHost.At(time);

    private static string Visit(int ms = 2, int status = 204) =>
        $$"""{"Method":"POST","Route":"/api/v1/visits","Status":{{status}},"Ms":{{ms}}}""";

    private static string Gateway(string id, string route, int status, string refusal = "-") =>
        $$"""{"requestId":"{{id}}","method":"GET","route":"{{route}}","status":"{{status}}","ms":"3","refusal":"{{refusal}}","gatewayError":"-"}""";

    private Task<List<TelemetryTotal>> TotalsAsync(TelemetryPeriod period = TelemetryPeriod.Day) =>
        _job.ReadAsync(db => db.TelemetryTotals
            .Where(total => total.Period == period)
            .OrderBy(total => total.StartsAt).ThenBy(total => total.Kind).ThenBy(total => total.Name).ThenBy(total => total.Code)
            .ToListAsync(Ct));

    private Task<List<string>> DaysAsync() => _job.ReadAsync(async db =>
        (await db.TelemetryDays.OrderBy(day => day.Day).ToListAsync(Ct)).ConvertAll(day => $"{day.Day:yyyy-MM-dd}"));
}
