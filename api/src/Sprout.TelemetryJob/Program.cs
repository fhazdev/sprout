using Amazon.Lambda.RuntimeSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sprout.Application;
using Sprout.Application.Abstractions;
using Sprout.Application.Features.Telemetry;
using Sprout.Application.Features.Telemetry.CollectTelemetry;
using Sprout.Infrastructure;
using Sprout.Infrastructure.Settings;

// Adds up the API's logs once a day. See docs/plan.md, under "Telemetry".
// Its settings are beside the program, whichever folder it is started from.
var builder = Host.CreateApplicationBuilder(
    new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });

await builder.Configuration.AddParameterStoreAsync();
if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders().AddJsonConsole(options => options.UseUtcTimestamp = true);
}

builder.Services.AddOptions<TelemetryJobOptions>().BindConfiguration("TelemetryJob");
builder.Services
    .AddSingleton(TimeProvider.System)
    .AddTelemetryJob()
    .AddTelemetryJobInfrastructure();

using var host = builder.Build();

// Lambda sets this. Anywhere else, the job runs once and stops.
if (Environment.GetEnvironmentVariable("AWS_LAMBDA_RUNTIME_API") is null)
{
    await RunAsync();
    return;
}

using var lambda = LambdaBootstrapBuilder.Create((Stream _) => RunAsync()).Build();
await lambda.RunAsync();

async Task RunAsync()
{
    await using var scope = host.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ICommandHandler<CollectTelemetryCommand>>()
        .Handle(new CollectTelemetryCommand());
}
