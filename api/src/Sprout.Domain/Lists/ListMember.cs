using Sprout.Domain.Common;

namespace Sprout.Domain.Lists;

/// <summary>A person on a list, or an invitation waiting for them to sign in.</summary>
public sealed class ListMember : Entity
{
    private ListMember() { }

    public Guid TodoListId { get; private set; }

    /// <summary>Null until an invitation is accepted.</summary>
    public Guid? UserId { get; private set; }

    /// <summary>The address invited, kept after it is accepted. Null for the owner.</summary>
    public string? InvitedEmail { get; private set; }

    public ListRole Role { get; private set; }

    public MembershipStatus Status { get; private set; }

    /// <summary>This person's sort for this list.</summary>
    public SortMode Sort { get; private set; } = SortMode.Category;

    /// <summary>Whether this person has the completed section open on this list.</summary>
    public bool ShowCompleted { get; private set; }

    internal static ListMember Owner(Guid todoListId, Guid userId) => new()
    {
        TodoListId = todoListId,
        UserId = userId,
        Role = ListRole.Owner,
        Status = MembershipStatus.Active,
    };

    internal static ListMember Invitation(Guid todoListId, string email) => new()
    {
        TodoListId = todoListId,
        InvitedEmail = email,
        Role = ListRole.Editor,
        Status = MembershipStatus.Invited,
    };

    /// <summary>Gives a waiting invitation to the person who signed in with its address.</summary>
    public void Accept(Guid userId)
    {
        if (Status == MembershipStatus.Active)
        {
            throw new DomainException("That invitation has already been accepted.");
        }

        UserId = userId;
        Status = MembershipStatus.Active;
        Touch();
    }

    public void SetSort(SortMode sort)
    {
        Sort = sort;
        Touch();
    }

    public void SetShowCompleted(bool showCompleted)
    {
        ShowCompleted = showCompleted;
        Touch();
    }
}
