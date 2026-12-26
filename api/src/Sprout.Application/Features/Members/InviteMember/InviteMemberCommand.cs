namespace Sprout.Application.Features.Members.InviteMember;

/// <summary>
/// Shares a list with someone. They join at once if they have an account, or when they first sign in.
/// </summary>
public sealed record InviteMemberCommand(Guid ListId, string Email) : ICommand<MemberResponse>;
