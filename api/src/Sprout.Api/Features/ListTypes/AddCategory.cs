using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.ListTypes.AddCategory;

namespace Sprout.Api.Features.ListTypes;

public sealed record AddCategoryRequest(string Name);

internal static class AddCategory
{
    public static void MapAddCategory(this IEndpointRouteBuilder routes) =>
        routes.MapPost("", async (
                Guid listTypeId, AddCategoryRequest request,
                ICommandHandler<AddCategoryCommand, IReadOnlyList<CategoryResponse>> handler,
                CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(new AddCategoryCommand(listTypeId, request.Name), ct)))
            .WithName(nameof(AddCategory));
}
