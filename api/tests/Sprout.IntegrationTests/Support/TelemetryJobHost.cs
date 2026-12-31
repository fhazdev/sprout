using System.Globalization;
using System.Net;
using Amazon;
using Amazon.Budgets;
using Amazon.Budgets.Model;
using Amazon.CloudWatchLogs;
using Amazon.CloudWatchLogs.Model;
using Amazon.Runtime;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Sprout.Application;
using Sprout.Application.Abstractions;
using Sprout.Application.Features.Telemetry;
using Sprout.Application.Features.Telemetry.CollectTelemetry;
using Sprout.Infrastructure;
using Sprout.Infrastructure.Persistence;

namespace Sprout.IntegrationTests.Support;

/// <summary>
/// The daily telemetry job with an empty database of its own, because its totals cover everyone. It stands in for
/// CloudWatch, AWS Budgets and Neon's API, which all answer from what a test sets here.
/// </summary>
public sealed class TelemetryJobHost : IAsyncDisposable
{
    private const string ApiLogGroup = "/aws/lambda/test-api";
    private const string GatewayLogGroup = "/aws/vendedlogs/test-gateway";

    private readonly ServiceProvider _services;

    private TelemetryJobHost(string connectionString)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Sprout"] = connectionString,
            ["TelemetryJob:ApiLogGroup"] = ApiLogGroup,
            ["TelemetryJob:GatewayLogGroup"] = GatewayLogGroup,
            ["TelemetryJob:AccountId"] = "123456789012",
            ["TelemetryJob:Budget"] = "test-total",
            ["TelemetryJob:LogRetentionDays"] = "7",
            ["Neon:ProjectId"] = "test-project",
            ["Neon:ApiKey"] = "test-key",
        };
        Configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddOptions<TelemetryJobOptions>().BindConfiguration("TelemetryJob");
        services
            .AddLogging(logging => logging.AddProvider(Warnings))
            .AddSingleton<IConfiguration>(Configuration)
            .AddSingleton<TimeProvider>(Clock)
            .AddTelemetryJob()
            .AddTelemetryJobInfrastructure()
            .AddSingleton<IAmazonCloudWatchLogs>(CloudWatch)
            .AddSingleton<IAmazonBudgets>(Budgets)
            .ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(new RequireQueryNames()));
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => Neon));
        _services = services.BuildServiceProvider(validateScopes: true);
    }

    public IConfiguration Configuration { get; }

    public FakeClock Clock { get; } = new();

    public FakeCloudWatch CloudWatch { get; } = new();

    public FakeBudgets Budgets { get; } = new();

    public FakeNeon Neon { get; } = new();

    public WarningLog Warnings { get; } = new();

    public static async Task<TelemetryJobHost> StartAsync(SproutApi api)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            api.Services.GetRequiredService<IConfiguration>().GetConnectionString("Sprout"))
        {
            Database = $"telemetry_{Guid.NewGuid():N}",
        };
        var host = new TelemetryJobHost(connection.ConnectionString);
        await host.WithDbAsync(db => db.Database.MigrateAsync(TestContext.Current.CancellationToken));
        return host;
    }

    public async Task RunAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICommandHandler<CollectTelemetryCommand>>()
            .Handle(new CollectTelemetryCommand(), TestContext.Current.CancellationToken);
    }

    public async Task WithDbAsync(Func<AppDbContext, Task> action)
    {
        await using var scope = _services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task<T> ReadAsync<T>(Func<AppDbContext, Task<T>> read)
    {
        await using var scope = _services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public bool Handles(System.Type service)
    {
        using var scope = _services.CreateScope();
        return scope.ServiceProvider.GetService(service) is not null;
    }

    public async ValueTask DisposeAsync()
    {
        await WithDbAsync(db => db.Database.EnsureDeletedAsync());
        await _services.DisposeAsync();
        CloudWatch.Dispose();
        Budgets.Dispose();
        Neon.Dispose();
        Warnings.Dispose();
    }

    public sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = At("2027-03-10T09:00");

        public override DateTimeOffset GetUtcNow() => Now;
    }

    public static DateTimeOffset At(string time) =>
        DateTimeOffset.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>Keeps the job's warnings.</summary>
    public sealed class WarningLog : ILoggerProvider, ILogger
    {
        public List<string> Messages { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Messages.Add(formatter(state, exception));
            }
        }

        public void Dispose()
        {
        }
    }

    /// <summary>Answers with two lines at a time, and an empty page first, as CloudWatch may.</summary>
    public sealed class FakeCloudWatch() : AmazonCloudWatchLogsClient(new AnonymousAWSCredentials(), RegionEndpoint.USWest2)
    {
        private readonly List<(string Group, long Time, string Text)> _lines = [];

        public List<FilterLogEventsRequest> Requests { get; } = [];

        /// <summary>Makes reading any day from this one on fail.</summary>
        public DateTimeOffset? FailsFrom { get; set; }

        public void AddApi(string time, params string[] lines) => Add(ApiLogGroup, time, lines);

        public void AddGateway(string time, params string[] lines) => Add(GatewayLogGroup, time, lines);

        public override Task<FilterLogEventsResponse> FilterLogEventsAsync(
            FilterLogEventsRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            if (request.StartTime >= FailsFrom?.ToUnixTimeMilliseconds())
            {
                throw new AmazonCloudWatchLogsException("Not today.");
            }

            var page = int.Parse(request.NextToken ?? "0", CultureInfo.InvariantCulture);
            var lines = _lines
                .Where(line => line.Group == request.LogGroupName
                    && line.Time >= request.StartTime && line.Time <= request.EndTime)
                .ToList();
            return Task.FromResult(new FilterLogEventsResponse
            {
                Events = page == 0 ? null : [.. lines.Skip((page - 1) * 2).Take(2)
                    .Select(line => new FilteredLogEvent { Timestamp = line.Time, Message = line.Text })],
                NextToken = page * 2 < lines.Count ? $"{page + 1}" : null,
            });
        }

        private void Add(string group, string time, string[] lines) =>
            _lines.AddRange(lines.Select(line => (group, At(time).ToUnixTimeMilliseconds(), line)));
    }

    public sealed class FakeBudgets() : AmazonBudgetsClient(new AnonymousAWSCredentials(), RegionEndpoint.USEast1)
    {
        public decimal Spend { get; set; } = 0.42m;

        public override Task<DescribeBudgetResponse> DescribeBudgetAsync(
            DescribeBudgetRequest request, CancellationToken cancellationToken = default)
        {
            (request.AccountId, request.BudgetName).ShouldBe(("123456789012", "test-total"));
            return Task.FromResult(new DescribeBudgetResponse
            {
                Budget = new() { CalculatedSpend = new() { ActualSpend = new() { Amount = Spend, Unit = "USD" } } },
            });
        }
    }

    public sealed class FakeNeon : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests++;
            request.RequestUri!.AbsoluteUri.ShouldBe("https://console.neon.tech/api/v2/projects/test-project");
            request.Headers.Authorization!.ToString().ShouldBe("Bearer test-key");
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(
                    """{"project": {"id": "test-project", "compute_time_seconds": 7200, "synthetic_storage_size": 31457280}}"""),
            });
        }
    }
}
