namespace Sprout.Domain.Lists;

// Stored as numbers. Add new values at the end, and update the check constraints.

public enum ListRole
{
    /// <summary>Created the list. Can also rename, delete and share it.</summary>
    Owner = 0,

    /// <summary>Can read the list and change its items.</summary>
    Editor = 1,
}

public enum MembershipStatus
{
    Invited = 0,
    Active = 1,
}

public enum SortMode
{
    /// <summary>Grouped in the type's category order.</summary>
    Category = 0,

    /// <summary>The order items were added.</summary>
    MyOrder = 1,

    /// <summary>Soonest first, then items with no date.</summary>
    DueDate = 2,

    Alphabetical = 3,
}
