using Sprout.Application.Features.Lists;

namespace Sprout.Application.Features.Items.AddItem;

internal sealed class AddItemHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<AddItemCommand, ItemResponse>
{
    public async Task<ItemResponse> Handle(AddItemCommand command, CancellationToken ct = default)
    {
        // The new item goes after the last one, so that is the only one needed.
        var list = await db.TodoLists
            .Include(list => list.Items.OrderByDescending(item => item.Position).Take(1))
            .GetVisibleAsync(command.ListId, currentUser, ct);
        await db.RequireCategoryAsync(list, command.CategoryId, ct);

        var item = list.AddItem(command.Text, command.CategoryId, command.DueOn, currentUser.Id);
        await db.SaveChangesAsync(ct);

        return ItemResponse.From(item);
    }
}
