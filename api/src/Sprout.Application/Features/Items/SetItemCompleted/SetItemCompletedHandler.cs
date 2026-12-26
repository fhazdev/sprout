namespace Sprout.Application.Features.Items.SetItemCompleted;

internal sealed class SetItemCompletedHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<SetItemCompletedCommand, ItemResponse>
{
    public async Task<ItemResponse> Handle(SetItemCompletedCommand command, CancellationToken ct = default)
    {
        var (list, item) = await db.GetItemAsync(command.ListId, command.ItemId, currentUser, ct);

        item.SetCompleted(command.IsCompleted, currentUser.Id);
        list.Touch();
        await db.SaveChangesAsync(ct);

        return ItemResponse.From(item);
    }
}
