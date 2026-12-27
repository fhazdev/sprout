namespace Sprout.Application.Features.ListTypes.DeleteListType;

internal sealed class DeleteListTypeHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<DeleteListTypeCommand>
{
    public async Task Handle(DeleteListTypeCommand command, CancellationToken ct = default)
    {
        var type = await db.ListTypes.GetOwnedAsync(command.ListTypeId, currentUser, ct);
        if (await db.TodoLists.TagWith("Lists").AnyAsync(list => list.ListTypeId == type.Id, ct))
        {
            throw new ConflictException($"{type.Name} still has lists. Delete them first.");
        }

        db.ListTypes.Remove(type);
        await db.SaveChangesAsync(ct);
    }
}
