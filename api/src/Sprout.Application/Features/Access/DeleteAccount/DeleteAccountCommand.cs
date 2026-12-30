namespace Sprout.Application.Features.Access.DeleteAccount;

/// <summary>
/// Deletes the caller's account, everything they own, and every copy of their address. Items they added to other
/// people's lists stay, without saying who added them.
/// </summary>
public sealed record DeleteAccountCommand : ICommand;
