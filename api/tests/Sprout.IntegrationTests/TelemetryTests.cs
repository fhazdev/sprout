using System.Diagnostics;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Serilog.Events;
using Sprout.Domain.ListTypes;
using Sprout.Domain.Users;
using Sprout.Infrastructure.Persistence;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests;

public sealed class TelemetryTests(SproutApi api)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_request_logs_itself_its_operations_and_its_queries()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        await maya.AddItemAsync(list, "Milk");
        await maya.AddItemAsync(list, "Bread");
        var before = (await api.Logs.ForAsync(maya)).Count;

        await maya.GetListAsync(list);

        // Tests count every connection as slow, so those lines are left out.
        var lines = (await api.Logs.ForAsync(maya)).Skip(before)
            .Where(line => !line.Properties.ContainsKey("ConnectMs")).ToList();
        lines.Select(Describe).ShouldBe(
        [
            "GetAccount.Account 1",
            "GetAccount Ok",
            "GetList.List 5",
            "GetList.Items 2",
            "GetList.Members 1",
            "GetList Ok",
            "GET /api/v1/lists/{listId:guid} 200",
        ]);
        lines.ShouldAllBe(line => Number(line, "Ms") >= 0);
        lines.Where(line => line.Properties.ContainsKey("Query"))
            .ShouldAllBe(query => Number(query, "Scanned") >= Number(query, "Rows"));
    }

    [Fact]
    public async Task A_visit_is_one_log_line_and_needs_no_account_or_database()
    {
        var visitor = api.NewPerson();
        visitor.UseToken(null);
        visitor.UseClient("web/1.4.0");

        await visitor.SendAsync(HttpMethod.Post, "visits");

        var line = (await api.Logs.ForAsync(visitor)).ShouldHaveSingleItem();
        Describe(line).ShouldBe("POST /api/v1/visits 204");
        line.Properties["Client"].ShouldBe(new ScalarValue("web/1.4.0"));
    }

    [Fact]
    public async Task A_change_logs_how_many_rows_it_changed()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();

        await maya.AddItemAsync(list, "Milk");

        // The new item, and the list's last change.
        (await api.Logs.ForAsync(maya)).Select(Describe).ShouldContain("AddItem.Save 2");
    }

    [Fact]
    public async Task A_refusal_logs_why()
    {
        var maya = await api.NewMemberAsync();
        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.NotFound, "not_found", HttpMethod.Get, $"lists/{Guid.NewGuid()}");
        await maya.ShouldRefuseFieldAsync("name", HttpMethod.Post, "list-types", new { name = "" });
        var stranger = api.NewPerson();
        await stranger.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", HttpMethod.Post, "sign-in");

        var lines = (await api.Logs.ForAsync(maya)).Select(Describe).ToList();
        lines.ShouldContain("GetList NotFoundException");
        lines.ShouldContain("GET /api/v1/lists/{listId:guid} 404 not_found");
        lines.ShouldContain("CreateListType ValidationException");
        (await api.Logs.ForAsync(stranger)).Select(Describe).ShouldContain("POST /api/v1/sign-in 403 not_approved");
    }

    [Fact]
    public async Task The_gateways_request_id_is_logged_only_if_it_looks_like_one()
    {
        var maya = await api.NewMemberAsync();

        foreach (var id in (string[])["JKJaXmPLvHcESHA=", "maya@example.com", ""])
        {
            maya.UseHeader("X-Gateway-Request-Id", id);
            await maya.SendAsync(HttpMethod.Get, "lists");
        }

        (await api.Logs.ForAsync(maya)).Where(line => line.Properties.ContainsKey("GatewayRequestId"))
            .ShouldHaveSingleItem().Properties["GatewayRequestId"].ShouldBe(new ScalarValue("JKJaXmPLvHcESHA="));
    }

    [Fact]
    public async Task The_app_version_is_logged_only_if_it_looks_like_one()
    {
        var maya = await api.NewMemberAsync();

        await SendAsync("android/1.4.0");
        await SendAsync("web/<script>");
        await SendAsync("");

        (await api.Logs.ForAsync(maya)).Where(line => line.Properties.ContainsKey("Client"))
            .ShouldHaveSingleItem().Properties["Client"].ShouldBe(new ScalarValue("android/1.4.0"));

        Task SendAsync(string client)
        {
            maya.UseClient(client);
            return maya.SendAsync(HttpMethod.Get, "lists");
        }
    }

    [Fact]
    public async Task A_measured_read_reports_every_row_it_had_to_look_at()
    {
        await RunAsync(async db =>
        {
            await db.Database.ExecuteSqlAsync(
                $"""
                CREATE TEMP TABLE numbers AS SELECT n, n % 100 AS remainder FROM generate_series(1, 10000) AS n;
                CREATE INDEX ix_numbers_n ON numbers (n);
                ANALYZE numbers;
                """,
                Ct);

            (await db.Database.SqlQuery<int>($"SELECT n AS \"Value\" FROM numbers WHERE remainder = 0")
                .TagWith("FullScan").ToListAsync(Ct)).Count.ShouldBe(100);
            (await db.Database.SqlQuery<int>($"SELECT n AS \"Value\" FROM numbers WHERE n = 7")
                .TagWith("ByIndex").ToListAsync(Ct)).Count.ShouldBe(1);
            await db.Database.SqlQuery<int>($"SELECT n AS \"Value\" FROM numbers")
                .TagWith("StopsEarly").FirstAsync(Ct);
        },
        lines =>
        {
            var full = lines.Single(line => Describe(line) == "FullScan 100");
            (Number(full, "Scanned"), full.Properties["FullScans"].ToString(), full.Properties["Indexes"].ToString())
                .ShouldBe((10_000, "[\"numbers\"]", "[]"));

            var indexed = lines.Single(line => Describe(line) == "ByIndex 1");
            (Number(indexed, "Scanned"), indexed.Properties["FullScans"].ToString(), indexed.Properties["Indexes"].ToString())
                .ShouldBe((1, "[]", "[\"ix_numbers_n\"]"));

            lines.Select(Describe).ShouldContain("StopsEarly 1");
        });
    }

    [Fact]
    public async Task A_query_that_fails_is_logged_without_its_values()
    {
        await RunAsync(
            db => Should.ThrowAsync<Exception>(() => db.Database
                .SqlQuery<int>($"SELECT CAST({"secret"} AS int) AS \"Value\"").TagWith("Broken").ToListAsync(Ct)),
            lines =>
            {
                var line = lines.Single(line => line.Properties.ContainsKey("Error"));
                (line.Properties["Query"], line.Properties["Error"])
                    .ShouldBe((new ScalarValue("Broken"), new ScalarValue("22P02")));
                lines.ShouldAllBe(other => !LogCapture.ToJson(other).Contains("secret"));
            });
    }

    [Fact]
    public async Task A_query_that_fails_part_way_is_not_logged_as_a_success()
    {
        await RunAsync(
            db => Should.ThrowAsync<Exception>(() => db.Database
                .SqlQuery<int>($"SELECT 1 / (9000 - n) AS \"Value\" FROM generate_series(1, 10000) AS n")
                .TagWith("PartWay").ToListAsync(Ct)),
            lines => lines.Where(line => line.Properties.ContainsKey("Query")).Select(Describe)
                .ShouldBe(["PartWay Incomplete"]));
    }

    [Fact]
    public async Task A_save_that_fails_part_way_is_not_logged_as_a_success()
    {
        var owner = User.Create(Guid.NewGuid().ToString(), $"{Guid.NewGuid()}@example.com", "Maya Kern");

        await RunAsync(
            db =>
            {
                // All in one command, where only a later statement fails.
                db.AddRange(owner, ListType.Create(owner.Id, "Books"), ListType.Create(owner.Id, "BOOKS"));
                return Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
            },
            lines => lines.Where(line => line.Properties.ContainsKey("Query"))
                .ShouldHaveSingleItem().Properties.ShouldContainKey("Error"));
    }

    [Fact]
    public async Task A_query_that_is_canceled_is_logged()
    {
        using var canceled = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        canceled.CancelAfter(TimeSpan.FromMilliseconds(200));

        await RunAsync(
            db => Should.ThrowAsync<OperationCanceledException>(() => db.Database
                .SqlQuery<int>($"SELECT 1 AS \"Value\" FROM pg_sleep(20)").TagWith("Slow").ToListAsync(canceled.Token)),
            lines => lines.Where(line => line.Properties.ContainsKey("Query")).Select(Describe)
                .ShouldBe(["Slow Canceled"]));
    }

    [Fact]
    public async Task A_read_that_cannot_be_measured_is_still_one_successful_query()
    {
        await RunAsync(async db =>
        {
            await db.Database.ExecuteSqlAsync($"CREATE TEMP SEQUENCE attempts", Ct);

            // Works the first time, and divides by zero when it is measured.
            await db.Database.SqlQuery<int>($"SELECT (1 / (2 - nextval('attempts')))::int AS \"Value\"")
                .TagWith("Once").ToListAsync(Ct);
        },
        lines =>
        {
            lines.Where(line => line.Properties.ContainsKey("Query")).Select(Describe).ShouldContain("Once 1");
            lines.ShouldNotContain(line => line.Properties.ContainsKey("Error"));
            lines.Single(line => line.Properties.ContainsKey("MeasureError")).Properties["MeasureError"]
                .ShouldBe(new ScalarValue("22012"));
        });
    }

    [Fact]
    public async Task A_refusal_logs_why_even_if_the_caller_does_not_accept_JSON()
    {
        var maya = await api.NewMemberAsync();
        maya.Accept("text/html");

        await maya.TrySendAsync(HttpMethod.Get, $"lists/{Guid.NewGuid()}");
        await maya.TrySendAsync(HttpMethod.Get, "nothing-here");

        var lines = (await api.Logs.ForAsync(maya)).Select(Describe).ToList();
        lines.ShouldContain("GET /api/v1/lists/{listId:guid} 404 not_found");
        lines.ShouldContain("GET unknown 404 not_found");
    }

    [Fact]
    public async Task Connecting_is_logged_when_it_is_slow()
    {
        var maya = await api.NewMemberAsync();

        (await api.Logs.ForAsync(maya)).ShouldContain(line => line.Properties.ContainsKey("ConnectMs"));
    }

    [Fact]
    public async Task Nothing_private_is_logged()
    {
        var maya = await api.NewMemberAsync("Private Person");
        var nina = await api.NewMemberAsync("Private Friend");
        var type = await maya.SendAsync<Application.Features.ListTypes.ListTypeResponse>(
            HttpMethod.Post, "list-types", new { name = "Private type", blurb = "Private blurb" });
        await maya.SendAsync(HttpMethod.Post, $"list-types/{type.Id}/categories", new { name = "Private category" });
        var list = await maya.CreateListAsync("Private list", "Private type");
        await maya.AddItemAsync(list, "Private item");
        await maya.InviteAsync(list, nina.Email);
        await maya.GetListAsync(list);

        // These errors have an address or a name in their message.
        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.Conflict, "conflict", HttpMethod.Post, $"lists/{list}/members", new { email = nina.Email });
        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.Conflict, "conflict", HttpMethod.Post, "list-types", new { name = "Private type" });
        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.BadRequest, "invalid_request", HttpMethod.Post, $"lists/{list}/items", "{\"text\": \"Private");

        var lines = (await api.Logs.ForAsync(maya)).Concat(await api.Logs.ForAsync(nina)).Select(LogCapture.ToJson).ToList();
        lines.Count.ShouldBeGreaterThan(50);
        lines.ShouldAllBe(line =>
            !line.Contains("Private") && !line.Contains("@example.com") && !line.Contains("eyJ")
            && !line.Contains(maya.SignInId) && !line.Contains(nina.SignInId));
    }

    [Fact]
    public async Task An_unexpected_error_is_logged_without_the_values_that_caused_it()
    {
        var maya = await api.NewMemberAsync();
        api.BeforeSave.Once(
            db => db.ChangeTracker.Entries<ListType>().Any(entry => entry.Entity.Name == "Private type"),
            () => throw new InvalidOperationException("Private outer", new ArgumentException("Private inner")));

        var problem = await maya.ShouldBeRefusedAsync(
            HttpStatusCode.InternalServerError, "server_error", HttpMethod.Post, "list-types", new { name = "Private type" });

        problem.Detail.ShouldBeNull();
        var lines = (await api.Logs.ForAsync(maya));
        lines.Count(line => line.Exception is InvalidOperationException).ShouldBe(1);
        lines[^1].Level.ShouldBe(LogEventLevel.Error);
        Describe(lines[^1]).ShouldBe("POST /api/v1/list-types 500 server_error");
        var json = lines.Select(LogCapture.ToJson).ToList();
        json.ShouldAllBe(line => !line.Contains("Private"));

        // What is left still says what went wrong and where.
        json.ShouldContain(line => line.Contains(nameof(InvalidOperationException))
            && line.Contains(nameof(ArgumentException)) && line.Contains("CreateListTypeHandler"));
    }

    /// <summary>Runs queries outside a request, and then checks what they logged.</summary>
    private async Task RunAsync(Func<AppDbContext, Task> action, Action<IReadOnlyList<LogEvent>> check)
    {
        using var activity = new Activity("test").Start();
        await api.WithDbAsync(async db =>
        {
            await db.Database.OpenConnectionAsync(Ct);
            await action(db);
        });
        check(api.Logs.For(activity.TraceId));
    }

    /// <summary>Shortens a line to what it is about, such as "GetList.Items 2".</summary>
    private static string Describe(LogEvent line)
    {
        string[] parts = ["Query", "Operation", "Method", "Route", "Rows", "Error", "Outcome", "Status", "Code"];
        return string.Join(' ', parts
            .Where(line.Properties.ContainsKey)
            .Select(part => ((ScalarValue)line.Properties[part]).Value));
    }

    private static double Number(LogEvent line, string name) =>
        Convert.ToDouble(((ScalarValue)line.Properties[name]).Value, System.Globalization.CultureInfo.InvariantCulture);
}
