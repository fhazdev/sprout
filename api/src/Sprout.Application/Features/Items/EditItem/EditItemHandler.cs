namespace Sprout.Application.Features.Items.EditItem;

internal sealed class EditItemHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<EditItemCommand, ItemResponse>
{
    public async Task<ItemResponse> Handle(EditItemCommand command, CancellationToken ct = default)
    {
        var (list, item) = await db.GetItemAsync(command.ListId, command.ItemId, currentUser, ct);
        await db.RequireCategoryAsync(list, command.CategoryId, ct);

        item.Edit(command.Text, command.CategoryId, command.DueOn);
        list.Touch();
        await db.SaveChangesAsync(ct);

        return ItemResponse.From(item);
    }
}
