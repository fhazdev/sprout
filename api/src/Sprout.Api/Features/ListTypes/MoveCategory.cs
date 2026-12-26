using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.ListTypes.MoveCategory;

namespace Sprout.Api.Features.ListTypes;

public sealed record MoveCategoryRequest(MoveDirection Direction);

internal static class MoveCategory
{
    public static void MapMoveCategory(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/{categoryId:guid}/move", async (
                Guid listTypeId, Guid categoryId, MoveCategoryRequest request,
                ICommandHandler<MoveCategoryCommand, IReadOnlyList<CategoryResponse>> handler,
                CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(
                    new MoveCategoryCommand(listTypeId, categoryId, request.Direction), ct)))
            .WithName(nameof(MoveCategory));
}
