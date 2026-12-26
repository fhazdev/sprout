using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Lists;

/// <summary>Decides who can see and change a list. Every handler that loads one goes through here.</summary>
internal static class ListAccess
{
    /// <summary>The lists a person is on. A waiting invitation has no person yet, so it does not count.</summary>
    public static IQueryable<TodoList> VisibleTo(this IQueryable<TodoList> lists, Guid userId) =>
        lists.Where(list => list.Members.Any(member => member.UserId == userId));

    /// <exception cref="NotFoundException">
    /// There is no such list, or the caller is not on it. The answer is the same, so that it gives nothing away.
    /// </exception>
    public static async Task<TodoList> GetVisibleAsync(
        this IQueryable<TodoList> lists, Guid listId, ICurrentUser currentUser, CancellationToken ct) =>
        await lists.TagWith("List").VisibleTo(currentUser.Id).SingleOrDefaultAsync(list => list.Id == listId, ct)
        ?? throw new NotFoundException("That list");

    /// <exception cref="NotFoundException">As for <see cref="GetVisibleAsync"/>.</exception>
    /// <exception cref="ForbiddenException">The caller is on the list, but does not own it.</exception>
    public static async Task<TodoList> GetOwnedAsync(
        this IQueryable<TodoList> lists, Guid listId, ICurrentUser currentUser, CancellationToken ct)
    {
        var list = await lists.GetVisibleAsync(listId, currentUser, ct);

        return list.OwnerId == currentUser.Id
            ? list
            : throw new ForbiddenException("Only the list's owner can do that.");
    }

    /// <summary>The caller's own membership, which holds their view settings.</summary>
    public static async Task<ListMember> GetOwnMembershipAsync(
        this IQueryable<ListMember> members, Guid listId, ICurrentUser currentUser, CancellationToken ct) =>
        await members.TagWith("Membership").SingleOrDefaultAsync(
            member => member.TodoListId == listId && member.UserId == currentUser.Id, ct)
        ?? throw new NotFoundException("That list");
}
