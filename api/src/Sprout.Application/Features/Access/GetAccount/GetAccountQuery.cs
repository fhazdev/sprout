namespace Sprout.Application.Features.Access.GetAccount;

/// <summary>Finds the caller's account. Returns null if they have none, or are no longer approved.</summary>
public sealed record GetAccountQuery(string SignInId) : IQuery<AccountResponse?>;

public sealed record AccountResponse(Guid Id, bool IsAppOwner);
