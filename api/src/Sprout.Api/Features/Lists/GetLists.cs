using Sprout.Application.Features.Lists.GetLists;

namespace Sprout.Api.Features.Lists;

internal static class GetLists
{
    public static void MapGetLists(this IEndpointRouteBuilder routes) =>
        routes.MapGet("", async (
                IQueryHandler<GetListsQuery, IReadOnlyList<ListSummaryResponse>> handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(new GetListsQuery(), ct)))
            .WithName(nameof(GetLists));
}
