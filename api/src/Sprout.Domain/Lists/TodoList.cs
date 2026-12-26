using Sprout.Domain.Common;
using Sprout.Domain.ListTypes;
using Sprout.Domain.Users;

namespace Sprout.Domain.Lists;

/// <summary>A list of items. Its <see cref="ListType"/> decides which categories the items can use.</summary>
public sealed class TodoList : Entity
{
    public const int MaxNameLength = 120;
    public const string DefaultName = "Untitled list";

    private readonly List<TodoItem> _items = [];
    private readonly List<ListMember> _members = [];

    private TodoList() { }

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Guid ListTypeId { get; private set; }

    /// <summary>Null unless it was loaded with the list.</summary>
    public ListType? ListType { get; private set; }

    public IReadOnlyList<TodoItem> Items => _items;

    public IReadOnlyList<ListMember> Members => _members;

    /// <summary>Creates a list with its owner as the first member.</summary>
    public static TodoList Create(Guid ownerId, string? name, Guid listTypeId)
    {
        var list = new TodoList { OwnerId = ownerId, Name = NormaliseName(name), ListTypeId = listTypeId };
        list._members.Add(ListMember.Owner(list.Id, ownerId));
        return list;
    }

    public void Rename(string? name)
    {
        Name = NormaliseName(name);
        Touch();
    }

    public TodoItem AddItem(string text, Guid? categoryId, DateOnly? dueOn, Guid createdBy)
    {
        var position = _items.Count == 0 ? 0 : _items.Max(item => item.Position) + 1;
        var item = new TodoItem(Id, text, categoryId, dueOn, position, createdBy);
        _items.Add(item);
        Touch();
        return item;
    }

    public void RemoveItem(TodoItem item)
    {
        _items.Remove(item);
        Touch();
    }

    /// <summary>Invites someone by email. The invitation waits until they sign in with that address.</summary>
    public ListMember Invite(string email)
    {
        var normalised = EmailAddress.Normalise(email);
        if (_members.Exists(member => member.InvitedEmail == normalised))
        {
            throw new DomainException($"{normalised} is already on this list.");
        }

        var member = ListMember.Invitation(Id, normalised);
        _members.Add(member);
        Touch();
        return member;
    }

    public void RemoveMember(ListMember member)
    {
        if (member.Role == ListRole.Owner)
        {
            throw new DomainException("The owner cannot be removed from their own list.");
        }

        _members.Remove(member);
        Touch();
    }

    /// <summary>The person's membership, or null if they are not on the list.</summary>
    public ListMember? MemberFor(Guid userId) => _members.Find(member => member.UserId == userId);

    private static string NormaliseName(string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? DefaultName
            : RequiredText.Normalise(name, "A list name", MaxNameLength);
}
