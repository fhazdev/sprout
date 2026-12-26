using Serilog;

namespace Sprout.Api.Errors;

internal static class ErrorResponses
{
    /// <summary>
    /// Answers every error with problem details (RFC 9457) and a "code" that the apps can rely on.
    /// </summary>
    public static IServiceCollection AddErrorResponses(this IServiceCollection services)
    {
        // Otherwise a request that cannot be read is only handled like other errors in development.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

        return services
            .AddExceptionHandler<ApiExceptionHandler>()
            .AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            {
                var details = context.ProblemDetails.Extensions;
                details.TryAdd("code", CodeFor(context.HttpContext.Response.StatusCode));

                // Added to the request's log line, so that refusals can be counted by reason.
                context.HttpContext.RequestServices.GetRequiredService<IDiagnosticContext>().Set("Code", details["code"]);
            });
    }

    /// <summary>The code for errors that come from the framework.</summary>
    private static string CodeFor(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => "not_signed_in",
        StatusCodes.Status403Forbidden => "forbidden",
        StatusCodes.Status404NotFound => "not_found",
        < StatusCodes.Status500InternalServerError => "invalid_request",
        _ => "server_error",
    };
}
