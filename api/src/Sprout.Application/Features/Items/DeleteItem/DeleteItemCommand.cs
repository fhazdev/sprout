namespace Sprout.Application.Features.Items.DeleteItem;

public sealed record DeleteItemCommand(Guid ListId, Guid ItemId) : ICommand;
