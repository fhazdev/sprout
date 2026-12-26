using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.ListTypes.CreateListType;

namespace Sprout.Api.Features.ListTypes;

public sealed record CreateListTypeRequest(string Name, string? Blurb = null);

internal static class CreateListType
{
    public static void MapCreateListType(this IEndpointRouteBuilder routes) =>
        routes.MapPost("", async (
                CreateListTypeRequest request, ICommandHandler<CreateListTypeCommand, ListTypeResponse> handler,
                CancellationToken ct) =>
            {
                var type = await handler.Handle(new CreateListTypeCommand(request.Name, request.Blurb), ct);
                return TypedResults.CreatedAtRoute(type, nameof(GetListTypes));
            })
            .WithName(nameof(CreateListType));
}
