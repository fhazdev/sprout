using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.ListTypes.GetListTypes;

namespace Sprout.Api.Features.ListTypes;

internal static class GetListTypes
{
    public static void MapGetListTypes(this IEndpointRouteBuilder routes) =>
        routes.MapGet("", async (
                IQueryHandler<GetListTypesQuery, IReadOnlyList<ListTypeResponse>> handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(new GetListTypesQuery(), ct)))
            .WithName(nameof(GetListTypes));
}
