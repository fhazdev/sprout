using Sprout.Application.Features.Lists.DeleteList;

namespace Sprout.Api.Features.Lists;

internal static class DeleteList
{
    public static void MapDeleteList(this IEndpointRouteBuilder routes) =>
        routes.MapDelete("/{listId:guid}", async (
                Guid listId, ICommandHandler<DeleteListCommand> handler, CancellationToken ct) =>
            {
                await handler.Handle(new DeleteListCommand(listId), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(DeleteList));
}
