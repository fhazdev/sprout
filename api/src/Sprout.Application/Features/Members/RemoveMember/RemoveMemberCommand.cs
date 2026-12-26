namespace Sprout.Application.Features.Members.RemoveMember;

/// <summary>Removes someone from a list, or withdraws an invitation. They stay on the allowlist.</summary>
public sealed record RemoveMemberCommand(Guid ListId, Guid MemberId) : ICommand;
