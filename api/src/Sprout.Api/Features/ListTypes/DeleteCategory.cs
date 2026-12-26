using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.ListTypes.DeleteCategory;

namespace Sprout.Api.Features.ListTypes;

internal static class DeleteCategory
{
    public static void MapDeleteCategory(this IEndpointRouteBuilder routes) =>
        routes.MapDelete("/{categoryId:guid}", async (
                Guid listTypeId, Guid categoryId,
                ICommandHandler<DeleteCategoryCommand, IReadOnlyList<CategoryResponse>> handler,
                CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(new DeleteCategoryCommand(listTypeId, categoryId), ct)))
            .WithName(nameof(DeleteCategory));
}
