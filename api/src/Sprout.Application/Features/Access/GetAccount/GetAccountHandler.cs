namespace Sprout.Application.Features.Access.GetAccount;

/// <summary>Runs on every request, so that removing someone from the allowlist takes effect at once.</summary>
internal sealed class GetAccountHandler(IAppDbContext db, Allowlist allowlist)
    : IQueryHandler<GetAccountQuery, AccountResponse?>
{
    public async Task<AccountResponse?> Handle(GetAccountQuery query, CancellationToken ct = default)
    {
        var account = await db.Users
            .TagWith("Account")
            .Where(user => user.SignInId == query.SignInId)
            .Select(user => new
            {
                user.Id,
                user.Email,
                IsApproved = db.ApprovedEmails.Any(approved => approved.Email == user.Email),
            })
            .SingleOrDefaultAsync(ct);

        if (account is null)
        {
            return null;
        }

        var isAppOwner = allowlist.IsAppOwner(account.Email);
        return isAppOwner || account.IsApproved ? new AccountResponse(account.Id, isAppOwner) : null;
    }
}
