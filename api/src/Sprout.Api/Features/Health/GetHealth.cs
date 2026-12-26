namespace Sprout.Api.Features.Health;

public static class GetHealth
{
    public sealed record Response(string Status);

    /// <summary>Reports that the API is running. It leaves the database alone, so that checks do not wake Neon.</summary>
    public static void MapGetHealth(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/health", () => TypedResults.Ok(new Response("ok")))
            .WithName(nameof(GetHealth));
}
