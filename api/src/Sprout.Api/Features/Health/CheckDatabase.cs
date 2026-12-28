using Sprout.Application.Features.Health.CheckDatabase;

namespace Sprout.Api.Features.Health;

internal static class CheckDatabase
{
    /// <summary>
    /// Reports that the API can use the database. Deployments call it inside AWS. API Gateway refuses it to anyone who
    /// has not signed in, so that strangers cannot keep Neon awake.
    /// </summary>
    public static void MapCheckDatabase(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/health/database", async (IQueryHandler<CheckDatabaseQuery, bool> handler, CancellationToken ct) =>
            {
                await handler.Handle(new CheckDatabaseQuery(), ct);
                return TypedResults.Ok(new HealthResponse("ok"));
            })
            .WithName(nameof(CheckDatabase))
            .WithTags("Health")
            .AllowAnonymous();
}
