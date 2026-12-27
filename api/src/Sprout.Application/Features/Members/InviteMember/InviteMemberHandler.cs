using Sprout.Application.Features.Access;
using Sprout.Application.Features.Lists;
using Sprout.Domain.Users;

namespace Sprout.Application.Features.Members.InviteMember;

internal sealed class InviteMemberHandler(IAppDbContext db, ICurrentUser currentUser, Allowlist allowlist)
    : ICommandHandler<InviteMemberCommand, MemberResponse>
{
    public async Task<MemberResponse> Handle(InviteMemberCommand command, CancellationToken ct = default)
    {
        var list = await db.TodoLists
            .Include(list => list.Members)
            .GetOwnedAsync(command.ListId, currentUser, ct);
        var email = EmailAddress.Normalise(command.Email);
        await ApproveAsync(email, ct);

        var user = await db.Users
            .TagWith("Account")
            .AsNoTracking()
            .SingleOrDefaultAsync(user => user.Email == email, ct);
        if (list.Members.Any(member => member.InvitedEmail == email || (user is not null && member.UserId == user.Id)))
        {
            throw new ConflictException($"{email} is already on this list.");
        }

        var member = list.Invite(email);
        if (user is not null)
        {
            member.Accept(user.Id);
        }

        await db.SaveChangesAsync(ct);

        return MemberResponse.From(
            new MemberRow(
                member.Id,
                list.Id,
                member.UserId,
                email,
                member.Role,
                member.Status,
                member.Sort,
                member.ShowCompleted,
                user?.DisplayName,
                user?.Email),
            currentUser.Id);
    }

    /// <summary>The app owner's invitations also approve the person. Others can only invite approved people.</summary>
    private async Task ApproveAsync(string email, CancellationToken ct)
    {
        if (await allowlist.IsApprovedAsync(email, ct))
        {
            return;
        }

        if (!currentUser.IsAppOwner)
        {
            throw FieldError.For("email", "This person has not been approved to use Sprout yet. Ask the app owner.");
        }

        db.ApprovedEmails.Add(ApprovedEmail.Create(email));
    }
}
