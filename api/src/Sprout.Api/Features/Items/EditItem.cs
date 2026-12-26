using Sprout.Application.Features.Items;
using Sprout.Application.Features.Items.EditItem;

namespace Sprout.Api.Features.Items;

/// <summary>Every field is required, so that leaving one out cannot clear it by accident. Send null to clear it.</summary>
public sealed record EditItemRequest(string Text, Guid? CategoryId, DateOnly? DueOn);

internal static class EditItem
{
    public static void MapEditItem(this IEndpointRouteBuilder routes) =>
        routes.MapPut("/{itemId:guid}", async (
                Guid listId, Guid itemId, EditItemRequest request,
                ICommandHandler<EditItemCommand, ItemResponse> handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(
                    new EditItemCommand(listId, itemId, request.Text, request.CategoryId, request.DueOn), ct)))
            .WithName(nameof(EditItem));
}
