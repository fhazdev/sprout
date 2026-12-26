using Sprout.Domain.ListTypes;

namespace Sprout.Domain.Lists;

/// <summary>The ways to sort a list's items.</summary>
public static class ItemOrdering
{
    public static IReadOnlyList<TodoItem> Sort(IEnumerable<TodoItem> items, ListType type, SortMode sort)
    {
        // Two people adding at once can give two items the same position, so the id settles ties.
        var byPosition = items.OrderBy(item => item.Position).ThenBy(item => item.Id);

        return sort switch
        {
            SortMode.Alphabetical => [.. byPosition.OrderBy(item => item.Text, StringComparer.OrdinalIgnoreCase)],
            SortMode.DueDate => [.. byPosition.OrderBy(item => item.DueOn ?? DateOnly.MaxValue)],
            SortMode.Category => [.. byPosition.OrderBy(CategoryPosition(type))],
            _ => [.. byPosition],
        };
    }

    /// <summary>
    /// True when no item is in one of the type's categories. The list then shows no category headings.
    /// </summary>
    public static bool IsPlain(IEnumerable<TodoItem> items, ListType type) =>
        !items.Any(item => item.CategoryId is { } id && type.FindCategory(id) is not null);

    /// <summary>Items without a category, or whose category has gone, sort last.</summary>
    private static Func<TodoItem, int> CategoryPosition(ListType type)
    {
        var positions = type.Categories.ToDictionary(category => category.Id, category => category.Position);

        return item => item.CategoryId is { } id && positions.TryGetValue(id, out var position)
            ? position
            : int.MaxValue;
    }
}
