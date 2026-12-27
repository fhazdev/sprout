using Sprout.Application.Features.Lists;
using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Items;

internal static class ItemAccess
{
    /// <summary>Loads one item with its list, but not the list's other items.</summary>
    public static async Task<(TodoList List, TodoItem Item)> GetItemAsync(
        this IAppDbContext db, Guid listId, Guid itemId, ICurrentUser currentUser, CancellationToken ct)
    {
        var list = await db.TodoLists
            .Include(list => list.Items.Where(item => item.Id == itemId))
            .GetVisibleAsync(listId, currentUser, ct);

        return (list, list.Items.SingleOrDefault() ?? throw new NotFoundException("That item"));
    }

    /// <summary>Checks that an item on this list can use the category. Null is always fine.</summary>
    public static async Task RequireCategoryAsync(
        this IAppDbContext db, TodoList list, Guid? categoryId, CancellationToken ct)
    {
        if (categoryId is not null && !await db.Categories.TagWith("Category").AnyAsync(
            category => category.Id == categoryId && category.ListTypeId == list.ListTypeId, ct))
        {
            throw FieldError.For("categoryId", "That category is not on this list.");
        }
    }
}
