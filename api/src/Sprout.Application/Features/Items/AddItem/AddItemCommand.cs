namespace Sprout.Application.Features.Items.AddItem;

public sealed record AddItemCommand(Guid ListId, string Text, Guid? CategoryId, DateOnly? DueOn)
    : ICommand<ItemResponse>;
