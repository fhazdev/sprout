using Sprout.Application.Features.Lists.SetShowCompleted;

namespace Sprout.Api.Features.Lists;

public sealed record SetShowCompletedRequest(bool ShowCompleted);

internal static class SetShowCompleted
{
    public static void MapSetShowCompleted(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{listId:guid}/show-completed", async (
                Guid listId, SetShowCompletedRequest request, ICommandHandler<SetShowCompletedCommand> handler,
                CancellationToken ct) =>
            {
                await handler.Handle(new SetShowCompletedCommand(listId, request.ShowCompleted), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(SetShowCompleted));
}
