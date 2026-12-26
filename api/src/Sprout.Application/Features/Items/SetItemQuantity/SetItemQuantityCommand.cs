namespace Sprout.Application.Features.Items.SetItemQuantity;

public sealed record SetItemQuantityCommand(Guid ListId, Guid ItemId, int Quantity) : ICommand<ItemResponse>;
