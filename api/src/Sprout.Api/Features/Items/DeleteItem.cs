using Sprout.Application.Features.Items.DeleteItem;

namespace Sprout.Api.Features.Items;

internal static class DeleteItem
{
    public static void MapDeleteItem(this IEndpointRouteBuilder routes) =>
        routes.MapDelete("/{itemId:guid}", async (
                Guid listId, Guid itemId, ICommandHandler<DeleteItemCommand> handler, CancellationToken ct) =>
            {
                await handler.Handle(new DeleteItemCommand(listId, itemId), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(DeleteItem));
}
