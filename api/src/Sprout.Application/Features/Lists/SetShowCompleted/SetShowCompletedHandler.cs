namespace Sprout.Application.Features.Lists.SetShowCompleted;

internal sealed class SetShowCompletedHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<SetShowCompletedCommand>
{
    public async Task Handle(SetShowCompletedCommand command, CancellationToken ct = default)
    {
        var member = await db.ListMembers.GetOwnMembershipAsync(command.ListId, currentUser, ct);

        member.SetShowCompleted(command.ShowCompleted);
        await db.SaveChangesAsync(ct);
    }
}
