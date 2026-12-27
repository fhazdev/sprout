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
                context.ProblemDetails.Extensions["code"] = ErrorCode.For(context.HttpContext));
    }
}
