namespace Sprout.Application.Features.Items.EditItem;

/// <summary>Replaces an item's text, category and due date. Null clears a category or date.</summary>
public sealed record EditItemCommand(Guid ListId, Guid ItemId, string Text, Guid? CategoryId, DateOnly? DueOn)
    : ICommand<ItemResponse>;
