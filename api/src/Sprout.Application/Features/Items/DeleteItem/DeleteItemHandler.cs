namespace Sprout.Application.Features.Items.DeleteItem;

internal sealed class DeleteItemHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<DeleteItemCommand>
{
    public async Task Handle(DeleteItemCommand command, CancellationToken ct = default)
    {
        var (list, item) = await db.GetItemAsync(command.ListId, command.ItemId, currentUser, ct);

        list.RemoveItem(item);
        await db.SaveChangesAsync(ct);
    }
}
