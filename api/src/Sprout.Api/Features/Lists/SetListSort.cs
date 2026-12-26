using Sprout.Application.Features.Lists.SetListSort;
using Sprout.Domain.Lists;

namespace Sprout.Api.Features.Lists;

public sealed record SetListSortRequest(SortMode Sort);

internal static class SetListSort
{
    public static void MapSetListSort(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{listId:guid}/sort", async (
                Guid listId, SetListSortRequest request, ICommandHandler<SetListSortCommand> handler,
                CancellationToken ct) =>
            {
                await handler.Handle(new SetListSortCommand(listId, request.Sort), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(SetListSort));
}
