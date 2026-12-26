using Sprout.Api.Features.Lists;
using Sprout.Application.Features.Items;
using Sprout.Application.Features.Items.AddItem;

namespace Sprout.Api.Features.Items;

public sealed record AddItemRequest(string Text, Guid? CategoryId = null, DateOnly? DueOn = null);

internal static class AddItem
{
    public static void MapAddItem(this IEndpointRouteBuilder routes) =>
        routes.MapPost("", async (
                Guid listId, AddItemRequest request, ICommandHandler<AddItemCommand, ItemResponse> handler,
                CancellationToken ct) =>
            {
                var item = await handler.Handle(
                    new AddItemCommand(listId, request.Text, request.CategoryId, request.DueOn), ct);
                return TypedResults.CreatedAtRoute(item, nameof(GetList), new { listId });
            })
            .WithName(nameof(AddItem));
}
