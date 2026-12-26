namespace Sprout.Application.Features.Items.SetItemQuantity;

internal sealed class SetItemQuantityHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<SetItemQuantityCommand, ItemResponse>
{
    public async Task<ItemResponse> Handle(SetItemQuantityCommand command, CancellationToken ct = default)
    {
        var (list, item) = await db.GetItemAsync(command.ListId, command.ItemId, currentUser, ct);

        item.SetQuantity(command.Quantity);
        list.Touch();
        await db.SaveChangesAsync(ct);

        return ItemResponse.From(item);
    }
}
