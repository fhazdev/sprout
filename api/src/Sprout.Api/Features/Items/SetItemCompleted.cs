using Sprout.Application.Features.Items;
using Sprout.Application.Features.Items.SetItemCompleted;

namespace Sprout.Api.Features.Items;

public sealed record SetItemCompletedRequest(bool IsCompleted);

internal static class SetItemCompleted
{
    public static void MapSetItemCompleted(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{itemId:guid}/completed", async (
                Guid listId, Guid itemId, SetItemCompletedRequest request,
                ICommandHandler<SetItemCompletedCommand, ItemResponse> handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(
                    new SetItemCompletedCommand(listId, itemId, request.IsCompleted), ct)))
            .WithName(nameof(SetItemCompleted));
}
