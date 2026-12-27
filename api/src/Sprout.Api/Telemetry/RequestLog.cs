using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Diagnostics;
using Serilog;
using Serilog.Events;
using Sprout.Api.Errors;
using Sprout.Application.Telemetry;

namespace Sprout.Api.Telemetry;

internal static partial class RequestLog
{
    /// <summary>The apps send their name and version in this header, such as "web/1.4.0".</summary>
    private const string ClientHeader = "X-Sprout-Client";

    /// <summary>API Gateway sends its own ID for the request in this header, and logs it too.</summary>
    private const string GatewayRequestHeader = "X-Gateway-Request-Id";

    private static int _hasAnswered;

    /// <summary>
    /// Writes one JSON object for each log line, for CloudWatch, or plain text in development. Levels come from
    /// configuration.
    /// </summary>
    public static void AddLogging(this WebApplicationBuilder builder) =>
        builder.Services.AddSerilog(
            (services, logger) =>
            {
                logger.ReadFrom.Configuration(builder.Configuration).ReadFrom.Services(services);
                if (builder.Environment.IsDevelopment())
                {
                    logger.WriteTo.Console();
                }
                else
                {
                    logger.WriteTo.Console(new PrivateJsonFormatter());
                }
            },
            preserveStaticLogger: true);

    /// <summary>Logs every request. It must come first, to see the final status and the whole time.</summary>
    public static void UseRequestLog(this WebApplication app) =>
        app.UseSerilogRequestLogging(options =>
        {
            options.Logger = app.Services.GetRequiredService<Serilog.ILogger>();
            options.MessageTemplate = "{Method} {Route} answered {Status} in {Ms} ms";
            options.GetMessageTemplateProperties = Describe;
        });

    /// <summary>Uses the route and not the path, so that requests can be counted by endpoint.</summary>
    private static IEnumerable<LogEventProperty> Describe(HttpContext context, string path, double elapsed, int status)
    {
        // The exception handler clears the endpoint, but keeps a copy.
        var endpoint = context.GetEndpoint() ?? context.Features.Get<IExceptionHandlerFeature>()?.Endpoint;
        var measuring = context.RequestServices.GetRequiredService<OperationLog>().MeasuringTime;

        yield return Property("Method", context.Request.Method);
        yield return Property("Route", (endpoint as RouteEndpoint)?.RoutePattern.RawText?.TrimEnd('/') ?? "unknown");
        yield return Property("Status", status);
        yield return Property("Ms", Math.Round(elapsed - measuring.TotalMilliseconds, 1));

        if (status >= StatusCodes.Status400BadRequest)
        {
            yield return Property("Code", ErrorCode.For(context));
        }

        var client = context.Request.Headers[ClientHeader].ToString();
        if (Client().IsMatch(client))
        {
            yield return Property("Client", client);
        }

        var gatewayRequestId = context.Request.Headers[GatewayRequestHeader].ToString();
        if (GatewayRequestId().IsMatch(gatewayRequestId))
        {
            yield return Property("GatewayRequestId", gatewayRequestId);
        }

        if (Interlocked.Exchange(ref _hasAnswered, 1) == 0)
        {
            yield return Property("ColdStart", true);
        }
    }

    private static LogEventProperty Property(string name, object value) => new(name, new ScalarValue(value));

    [GeneratedRegex(@"^(web|android)/[0-9.]{1,20}\z")]
    private static partial Regex Client();

    [GeneratedRegex(@"^[A-Za-z0-9+/=_-]{1,64}\z")]
    private static partial Regex GatewayRequestId();
}
