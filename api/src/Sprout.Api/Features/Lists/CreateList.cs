using Sprout.Application.Features.Lists.CreateList;

namespace Sprout.Api.Features.Lists;

public sealed record CreateListRequest(Guid ListTypeId, string? Name = null);

internal static class CreateList
{
    public static void MapCreateList(this IEndpointRouteBuilder routes) =>
        routes.MapPost("", async (
                CreateListRequest request,
                ICommandHandler<CreateListCommand, CreateListResponse> handler,
                CancellationToken ct) =>
            {
                var list = await handler.Handle(new CreateListCommand(request.Name, request.ListTypeId), ct);
                return TypedResults.CreatedAtRoute(list, nameof(GetList), new { listId = list.Id });
            })
            .WithName(nameof(CreateList));
}
