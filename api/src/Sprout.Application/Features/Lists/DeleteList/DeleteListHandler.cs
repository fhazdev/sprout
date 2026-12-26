namespace Sprout.Application.Features.Lists.DeleteList;

internal sealed class DeleteListHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<DeleteListCommand>
{
    public async Task Handle(DeleteListCommand command, CancellationToken ct = default)
    {
        var list = await db.TodoLists.GetOwnedAsync(command.ListId, currentUser, ct);

        // The database deletes its items and members.
        db.TodoLists.Remove(list);
        await db.SaveChangesAsync(ct);
    }
}
