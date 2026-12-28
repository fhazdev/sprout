using Sprout.Application.Features.ListTypes.SetHasQuantities;

namespace Sprout.Api.Features.ListTypes;

public sealed record SetHasQuantitiesRequest(bool HasQuantities);

internal static class SetHasQuantities
{
    public static void MapSetHasQuantities(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{listTypeId:guid}/has-quantities", async (
                Guid listTypeId, SetHasQuantitiesRequest request, ICommandHandler<SetHasQuantitiesCommand> handler,
                CancellationToken ct) =>
            {
                await handler.Handle(new SetHasQuantitiesCommand(listTypeId, request.HasQuantities), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(SetHasQuantities));
}
