using Sprout.Domain.Lists;
using Sprout.Domain.Users;

namespace Sprout.Application.Features.Access.SignIn;

internal sealed class SignInHandler(IAppDbContext db, ISignIn signIn, Allowlist allowlist)
    : ICommandHandler<SignInCommand, SignInResponse>
{
    public async Task<SignInResponse> Handle(SignInCommand command, CancellationToken ct = default)
    {
        var user = await FindAsync(ct) ?? await CreateOrLinkAsync(ct);

        return await allowlist.IsApprovedAsync(user.Email, ct)
            ? SignInResponse.From(user, allowlist.IsAppOwner(user.Email))
            : throw new NotApprovedException();
    }

    private Task<User?> FindAsync(CancellationToken ct) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.SignInId == signIn.Id, ct);

    private async Task<User> CreateOrLinkAsync(CancellationToken ct)
    {
        var profile = await signIn.GetProfileAsync(ct);
        var email = string.IsNullOrWhiteSpace(profile.Email) ? null : EmailAddress.Normalise(profile.Email);

        // An unverified address could belong to anyone, including someone who was invited.
        if (email is null || !profile.IsEmailVerified || !await allowlist.IsApprovedAsync(email, ct))
        {
            throw new NotApprovedException();
        }

        var user = await db.Users.SingleOrDefaultAsync(user => user.Email == email, ct);
        if (user is null)
        {
            user = User.Create(signIn.Id, email, profile.Name);
            db.Users.Add(user);
            db.ListTypes.AddRange(StarterTypes.For(user.Id));
            await AcceptInvitationsAsync(user, ct);
        }
        else
        {
            // The same person with a new id, after a change of sign-in provider.
            user.LinkSignIn(signIn.Id);
        }

        try
        {
            await db.SaveChangesAsync(ct);
            return user;
        }
        catch (ConflictException)
        {
            // An app can send its first two requests at once. The other one created the account.
            return await FindAsync(ct) ?? throw new NotApprovedException();
        }
    }

    private async Task AcceptInvitationsAsync(User user, CancellationToken ct)
    {
        var invitations = await db.ListMembers
            .Where(member => member.InvitedEmail == user.Email && member.Status == MembershipStatus.Invited)
            .ToListAsync(ct);

        foreach (var invitation in invitations)
        {
            invitation.Accept(user.Id);
        }
    }
}
