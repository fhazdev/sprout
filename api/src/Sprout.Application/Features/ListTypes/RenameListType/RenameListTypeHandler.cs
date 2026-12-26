namespace Sprout.Application.Features.ListTypes.RenameListType;

internal sealed class RenameListTypeHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<RenameListTypeCommand>
{
    public async Task Handle(RenameListTypeCommand command, CancellationToken ct = default)
    {
        var type = await db.ListTypes.GetOwnedAsync(command.ListTypeId, currentUser, ct);

        type.Rename(command.Name);
        await db.ListTypes.RequireUnusedNameAsync(type, ct);
        await db.SaveChangesAsync(ct);
    }
}
