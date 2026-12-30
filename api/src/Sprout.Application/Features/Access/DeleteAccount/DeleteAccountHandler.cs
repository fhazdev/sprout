namespace Sprout.Application.Features.Access.DeleteAccount;

internal sealed class DeleteAccountHandler(IAppDbContext db, ICurrentUser currentUser, ISignIn signIn)
    : ICommandHandler<DeleteAccountCommand>
{
    public async Task Handle(DeleteAccountCommand command, CancellationToken ct = default)
    {
        var user = await db.Users.TagWith("Account").SingleAsync(user => user.Id == currentUser.Id, ct);

        // The database deletes what belongs to these, such as items and memberships. Lists are named here because it
        // refuses to delete a type that still has one.
        db.TodoLists.RemoveRange(
            await db.TodoLists.TagWith("Lists").Where(list => list.OwnerId == user.Id).ToListAsync(ct));
        db.ListTypes.RemoveRange(
            await db.ListTypes.TagWith("Types").Where(type => type.OwnerId == user.Id).ToListAsync(ct));
        db.Users.Remove(user);

        // Without an approval, an app that is still signed in elsewhere cannot create the account again.
        db.ApprovedEmails.RemoveRange(
            await db.ApprovedEmails.TagWith("Approval").Where(approved => approved.Email == user.Email).ToListAsync(ct));
        db.ListMembers.RemoveRange(
            await db.ListMembers
                .TagWith("Invitations")
                .Where(member => member.InvitedEmail == user.Email && member.UserId == null)
                .ToListAsync(ct));

        // First, because it can be repeated. If the database then fails, the account is still there to try again with.
        await signIn.DeleteAsync(ct);
        await db.SaveChangesAsync(ct);
    }
}
