using Sprout.Application.Features.ListTypes.RenameListType;

namespace Sprout.Api.Features.ListTypes;

public sealed record RenameListTypeRequest(string Name);

internal static class RenameListType
{
    public static void MapRenameListType(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{listTypeId:guid}", async (
                Guid listTypeId, RenameListTypeRequest request, ICommandHandler<RenameListTypeCommand> handler,
                CancellationToken ct) =>
            {
                await handler.Handle(new RenameListTypeCommand(listTypeId, request.Name), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(RenameListType));
}
