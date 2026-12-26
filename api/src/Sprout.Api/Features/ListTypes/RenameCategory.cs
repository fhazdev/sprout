using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.ListTypes.RenameCategory;

namespace Sprout.Api.Features.ListTypes;

public sealed record RenameCategoryRequest(string Name);

internal static class RenameCategory
{
    public static void MapRenameCategory(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{categoryId:guid}", async (
                Guid listTypeId, Guid categoryId, RenameCategoryRequest request,
                ICommandHandler<RenameCategoryCommand, IReadOnlyList<CategoryResponse>> handler,
                CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(
                    new RenameCategoryCommand(listTypeId, categoryId, request.Name), ct)))
            .WithName(nameof(RenameCategory));
}
