namespace Sprout.Api.Features.Health;

public sealed record HealthResponse(string Status);

public static class GetHealth
{
    /// <summary>Reports that the API is running. It leaves the database alone, so that checks do not wake Neon.</summary>
    public static void MapGetHealth(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/health", () => TypedResults.Ok(new HealthResponse("ok")))
            .WithName(nameof(GetHealth))
            .WithTags("Health")
            .AllowAnonymous();
}
