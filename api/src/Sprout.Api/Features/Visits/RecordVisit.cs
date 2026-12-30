namespace Sprout.Api.Features.Visits;

internal static class RecordVisit
{
    /// <summary>
    /// The request's own log line is the record of the visit, so there is nothing else to do. Signed-out visitors count
    /// too, so anyone can call this. API Gateway limits how often: see infra/gateway.tf.
    /// </summary>
    public static void MapRecordVisit(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/visits", () => TypedResults.NoContent())
            .WithName(nameof(RecordVisit))
            .WithTags("Visits")
            .WithSummary("Count a visit, without saying whose it is")
            .AllowAnonymous();
}
