using Microsoft.Extensions.Options;
using Sprout.Domain.Lists;
using Sprout.Domain.Users;

namespace Sprout.Application.Features.Access.SignIn;

internal sealed class SignInHandler(
    IAppDbContext db, ISignIn signIn, Allowlist allowlist, IOptions<AccessOptions> options, TimeProvider clock)
    : ICommandHandler<SignInCommand, SignInResponse>
{
    public async Task<SignInResponse> Handle(SignInCommand command, CancellationToken ct = default)
    {
        var user = await FindAsync(ct);
        if (user is null)
        {
            user = await CreateOrLinkAsync(ct);
        }
        else if (!await allowlist.IsApprovedAsync(user.Email, ct))
        {
            throw new NotApprovedException();
        }

        // Checked every time, because an invitation can arrive while the account is being created.
        await AcceptInvitationsAsync(user, ct);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (ConflictException)
        {
            // An app can send its first two requests at once, so the other one may have created the account.
            if (await FindAsync(ct) is not { } saved)
            {
                throw;
            }

            user = saved;
        }

        return SignInResponse.From(user, allowlist.IsAppOwner(user.Email));
    }

    private Task<User?> FindAsync(CancellationToken ct) =>
        db.Users
            .TagWith("Account")
            .AsNoTracking()
            .SingleOrDefaultAsync(user => user.SignInId == signIn.Id, ct);

    private async Task<User> CreateOrLinkAsync(CancellationToken ct)
    {
        var profile = await signIn.GetProfileAsync(ct);
        var email = string.IsNullOrWhiteSpace(profile.Email) ? null : EmailAddress.Normalise(profile.Email);

        // An unverified address could belong to anyone, including someone who was invited.
        if (email is null || !profile.IsEmailVerified || !await allowlist.IsApprovedAsync(email, ct))
        {
            throw new NotApprovedException();
        }

        var user = await db.Users.TagWith("AccountByEmail").SingleOrDefaultAsync(user => user.Email == email, ct);
        if (user is null)
        {
            user = User.Create(signIn.Id, email, profile.Name);
            db.Users.Add(user);

            var types = StarterTypes.For(user.Id).ToList();
            db.ListTypes.AddRange(types);
            if (options.Value.SampleLists)
            {
                db.TodoLists.AddRange(SampleLists.For(user.Id, types, clock.GetUtcNow()));
            }
        }
        else
        {
            // The same person with a new id, after a change of sign-in provider.
            user.LinkSignIn(signIn.Id);
        }

        return user;
    }

    private async Task AcceptInvitationsAsync(User user, CancellationToken ct)
    {
        var invitations = await db.ListMembers
            .TagWith("Invitations")
            .Where(member => member.InvitedEmail == user.Email && member.Status == MembershipStatus.Invited)
            .ToListAsync(ct);

        foreach (var invitation in invitations)
        {
            invitation.Accept(user.Id);
        }
    }
}
