namespace Sprout.Application.Features.Lists.SetListSort;

internal sealed class SetListSortHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<SetListSortCommand>
{
    public async Task Handle(SetListSortCommand command, CancellationToken ct = default)
    {
        var member = await db.ListMembers.GetOwnMembershipAsync(command.ListId, currentUser, ct);

        member.SetSort(command.Sort);
        await db.SaveChangesAsync(ct);
    }
}
