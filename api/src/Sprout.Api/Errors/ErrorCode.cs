namespace Sprout.Api.Errors;

/// <summary>The code for a refused request, which goes in both the response and the log.</summary>
internal static class ErrorCode
{
    private static readonly object _key = new();

    public static void Set(HttpContext context, string code) => context.Items[_key] = code;

    /// <summary>The code that was set, or one based on the status if the error came from the framework.</summary>
    public static string For(HttpContext context) =>
        context.Items[_key] as string ?? context.Response.StatusCode switch
        {
            StatusCodes.Status401Unauthorized => "not_signed_in",
            StatusCodes.Status403Forbidden => "forbidden",
            StatusCodes.Status404NotFound => "not_found",
            < StatusCodes.Status500InternalServerError => "invalid_request",
            _ => "server_error",
        };
}
