using Sprout.Application.Features.ListTypes.DeleteListType;

namespace Sprout.Api.Features.ListTypes;

internal static class DeleteListType
{
    public static void MapDeleteListType(this IEndpointRouteBuilder routes) =>
        routes.MapDelete("/{listTypeId:guid}", async (
                Guid listTypeId, ICommandHandler<DeleteListTypeCommand> handler, CancellationToken ct) =>
            {
                await handler.Handle(new DeleteListTypeCommand(listTypeId), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(DeleteListType));
}
