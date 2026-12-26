using Sprout.Application.Features.Items;
using Sprout.Application.Features.Items.SetItemQuantity;

namespace Sprout.Api.Features.Items;

public sealed record SetItemQuantityRequest(int Quantity);

internal static class SetItemQuantity
{
    public static void MapSetItemQuantity(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{itemId:guid}/quantity", async (
                Guid listId, Guid itemId, SetItemQuantityRequest request,
                ICommandHandler<SetItemQuantityCommand, ItemResponse> handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(
                    new SetItemQuantityCommand(listId, itemId, request.Quantity), ct)))
            .WithName(nameof(SetItemQuantity));
}
