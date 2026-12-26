using Sprout.Application.Features.Lists.GetList;

namespace Sprout.Api.Features.Lists;

internal static class GetList
{
    public static void MapGetList(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/{listId:guid}", async (
                Guid listId, IQueryHandler<GetListQuery, ListResponse> handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(new GetListQuery(listId), ct)))
            .WithName(nameof(GetList));
}
