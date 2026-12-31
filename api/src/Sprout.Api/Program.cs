using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using Sprout.Api.Access;
using Sprout.Api.Errors;
using Sprout.Api.Features;
using Sprout.Api.Telemetry;
using Sprout.Application;
using Sprout.Application.Features.Telemetry;
using Sprout.Infrastructure;
using Sprout.Infrastructure.Settings;

var builder = WebApplication.CreateBuilder(args);

await builder.Configuration.AddParameterStoreAsync();
builder.AddLogging();

// The report needs to know where the job's days begin.
builder.Services.AddOptions<TelemetryJobOptions>().BindConfiguration("TelemetryJob");
builder.Services
    .AddApplication()
    .AddInfrastructure()
    .AddAccess()
    .AddErrorResponses()
    .AddOpenApi()
    // Does nothing unless the API is running on Lambda.
    .AddAWSLambdaHosting(LambdaEventSource.HttpApi);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));

    // Without this, the OpenAPI document says that every number can also be text.
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;

    // Without this, leaving out "isCompleted" would untick an item.
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

var app = builder.Build();

app.UseRequestLog();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapFeatures();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

await app.RunAsync();
