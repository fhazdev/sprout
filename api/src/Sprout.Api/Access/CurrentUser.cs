using Sprout.Application.Features.Access.GetAccount;

namespace Sprout.Api.Access;

/// <summary>Holds the account that <see cref="ApprovedAccountHandler"/> found for this request.</summary>
internal sealed class CurrentUser : ICurrentUser
{
    private AccountResponse? _account;

    public Guid Id => Account.Id;

    public bool IsAppOwner => Account.IsAppOwner;

    private AccountResponse Account =>
        _account ?? throw new InvalidOperationException("This endpoint does not require an approved account.");

    public void Set(AccountResponse account) => _account = account;
}
