namespace Sprout.Application.Features.Lists.RenameList;

internal sealed class RenameListHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<RenameListCommand>
{
    public async Task Handle(RenameListCommand command, CancellationToken ct = default)
    {
        var list = await db.TodoLists.GetOwnedAsync(command.ListId, currentUser, ct);

        list.Rename(command.Name);
        await db.SaveChangesAsync(ct);
    }
}
