using Sprout.Application.Features.Lists.RenameList;

namespace Sprout.Api.Features.Lists;

public sealed record RenameListRequest(string Name);

internal static class RenameList
{
    public static void MapRenameList(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{listId:guid}", async (
                Guid listId, RenameListRequest request, ICommandHandler<RenameListCommand> handler,
                CancellationToken ct) =>
            {
                await handler.Handle(new RenameListCommand(listId, request.Name), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(RenameList));
}
