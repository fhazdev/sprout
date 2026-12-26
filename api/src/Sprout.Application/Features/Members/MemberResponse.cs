using Sprout.Domain.Lists;
using Sprout.Domain.Users;

namespace Sprout.Application.Features.Members;

/// <param name="Id">The membership, not the person.</param>
/// <param name="DisplayName">The invited address, if they have not signed in yet.</param>
public sealed record MemberResponse(
    Guid Id,
    string DisplayName,
    string Email,
    string Initials,
    string AvatarColor,
    ListRole Role,
    MembershipStatus Status,
    bool IsYou)
{
    internal static MemberResponse From(MemberRow row, Guid currentUserId)
    {
        // The database makes sure that a member has either an account or an invited address.
        var email = row.AccountEmail ?? row.InvitedEmail!;
        var displayName = row.DisplayName ?? email;

        return new MemberResponse(
            row.Id,
            displayName,
            email,
            Avatar.InitialsFor(displayName),
            Avatar.ColorFor(email),
            row.Role,
            row.Status,
            row.UserId == currentUserId);
    }
}

/// <summary>What the database holds about a member. Names are null until an invitation is accepted.</summary>
internal sealed record MemberRow(
    Guid Id,
    Guid TodoListId,
    Guid? UserId,
    string? InvitedEmail,
    ListRole Role,
    MembershipStatus Status,
    SortMode Sort,
    bool ShowCompleted,
    string? DisplayName,
    string? AccountEmail);

internal static class MemberRows
{
    /// <summary>Adds each member's account. The owner comes first, then members, then waiting invitations.</summary>
    public static IQueryable<MemberRow> ToRows(this IQueryable<ListMember> members, IQueryable<User> users) =>
        members
            .OrderBy(member => member.Role)
            .ThenByDescending(member => member.Status)
            .ThenBy(member => member.CreatedAt)
            .LeftJoin(
                users,
                member => member.UserId,
                user => user.Id,
                (member, user) => new MemberRow(
                    member.Id,
                    member.TodoListId,
                    member.UserId,
                    member.InvitedEmail,
                    member.Role,
                    member.Status,
                    member.Sort,
                    member.ShowCompleted,
                    user!.DisplayName,
                    user.Email));
}
