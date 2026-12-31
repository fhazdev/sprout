using Sprout.Application.Features.Browser.RecordBrowserError;

namespace Sprout.Api.Features.Browser;

public sealed record RecordBrowserErrorRequest(string Type, string Place);

internal static class RecordBrowserError
{
    /// <summary>Anyone can call this, as with visits. API Gateway limits how often: see infra/gateway.tf.</summary>
    public static void MapRecordBrowserError(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/browser-errors", async (
                RecordBrowserErrorRequest request, ICommandHandler<RecordBrowserErrorCommand> handler,
                CancellationToken ct) =>
            {
                await handler.Handle(new RecordBrowserErrorCommand(request.Type, request.Place), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(RecordBrowserError))
            .WithTags("Browser")
            .WithSummary("Record an error in the web app, without its message or whose it is")
            .AllowAnonymous();
}
