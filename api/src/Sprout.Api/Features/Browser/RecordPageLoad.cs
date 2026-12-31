using Sprout.Application.Features.Browser.RecordPageLoad;

namespace Sprout.Api.Features.Browser;

/// <param name="Ms">From opening the address until the page had loaded.</param>
public sealed record RecordPageLoadRequest(double Ms);

internal static class RecordPageLoad
{
    /// <summary>Anyone can call this, as with visits. API Gateway limits how often: see infra/gateway.tf.</summary>
    public static void MapRecordPageLoad(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/page-loads", async (
                RecordPageLoadRequest request, ICommandHandler<RecordPageLoadCommand> handler, CancellationToken ct) =>
            {
                await handler.Handle(new RecordPageLoadCommand(request.Ms), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(RecordPageLoad))
            .WithTags("Browser")
            .WithSummary("Record how long a page took to load, without saying for whom")
            .AllowAnonymous();
}
