using Sprout.Application.Features.Lists;

namespace Sprout.Application.Features.Members.RemoveMember;

internal sealed class RemoveMemberHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<RemoveMemberCommand>
{
    public async Task Handle(RemoveMemberCommand command, CancellationToken ct = default)
    {
        var list = await db.TodoLists
            .Include(list => list.Members)
            .GetOwnedAsync(command.ListId, currentUser, ct);
        var member = list.Members.SingleOrDefault(member => member.Id == command.MemberId)
            ?? throw new NotFoundException("That person");

        list.RemoveMember(member);
        await db.SaveChangesAsync(ct);
    }
}
