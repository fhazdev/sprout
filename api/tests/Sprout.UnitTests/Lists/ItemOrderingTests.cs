using Sprout.Domain.Lists;
using Sprout.Domain.ListTypes;

namespace Sprout.UnitTests.Lists;

public sealed class ItemOrderingTests
{
    private static readonly Guid _owner = Guid.CreateVersion7();

    private readonly ListType _type = ListType.Create(
        _owner, "Grocery list", categories: ["Fresh produce", "Bread & bakery", "Dairy", "Pantry"]);

    private readonly TodoList _list;

    public ItemOrderingTests()
    {
        _list = TodoList.Create(_owner, "Groceries", _type.Id);

        // Not in category, date or alphabetical order, so that each sort gives a different result.
        Add("Stamps", null);
        Add("Olive oil", "Pantry");
        Add("bananas", "Fresh produce");
        Add("Sourdough", "Bread & bakery", new DateOnly(2027, 8, 15));
        Add("Rocket", "Fresh produce", new DateOnly(2027, 8, 13));
    }

    private void Add(string text, string? category, DateOnly? dueOn = null) =>
        _list.AddItem(text, category is null ? null : CategoryId(category), dueOn, _owner);

    private Guid CategoryId(string name) => _type.Categories.Single(category => category.Name == name).Id;

    private IEnumerable<string> Sorted(SortMode sort) =>
        ItemOrdering.Sort(_list.Items.Reverse(), _type, sort).Select(item => item.Text);

    [Fact]
    public void My_order_is_the_order_items_were_added() =>
        Sorted(SortMode.MyOrder).ShouldBe(["Stamps", "Olive oil", "bananas", "Sourdough", "Rocket"]);

    [Fact]
    public void Alphabetical_ignores_capitals() =>
        Sorted(SortMode.Alphabetical).ShouldBe(["bananas", "Olive oil", "Rocket", "Sourdough", "Stamps"]);

    [Fact]
    public void Due_date_puts_the_soonest_first_and_undated_items_last() =>
        Sorted(SortMode.DueDate).ShouldBe(["Rocket", "Sourdough", "Stamps", "Olive oil", "bananas"]);

    [Fact]
    public void Category_follows_the_types_order_with_uncategorised_items_last() =>
        Sorted(SortMode.Category).ShouldBe(["bananas", "Rocket", "Sourdough", "Olive oil", "Stamps"]);

    [Fact]
    public void Items_added_at_the_same_time_keep_a_fixed_order()
    {
        // Two people adding at once can give two items the same position.
        var items = Enumerable.Range(0, 5)
            .Select(_ => TodoList.Create(_owner, null, _type.Id).AddItem("Milk", null, null, _owner))
            .ToArray();

        foreach (var sort in Enum.GetValues<SortMode>())
        {
            ItemOrdering.Sort(items.Reverse(), _type, sort).ShouldBe(ItemOrdering.Sort(items, _type, sort));
        }
    }

    [Fact]
    public void Re_ordering_the_types_categories_re_groups_the_list()
    {
        for (var step = 0; step < 3; step++)
        {
            _type.MoveCategoryUp(CategoryId("Pantry"));
        }

        Sorted(SortMode.Category).ShouldBe(["Olive oil", "bananas", "Rocket", "Sourdough", "Stamps"]);
    }

    [Fact]
    public void Items_whose_category_was_deleted_count_as_uncategorised()
    {
        _type.RemoveCategory(CategoryId("Fresh produce"));

        Sorted(SortMode.Category).ShouldBe(["Sourdough", "Olive oil", "Stamps", "bananas", "Rocket"]);
    }

    [Fact]
    public void A_list_is_plain_until_an_item_is_in_a_category()
    {
        ItemOrdering.IsPlain([], _type).ShouldBeTrue();
        ItemOrdering.IsPlain(_list.Items.Where(item => item.CategoryId is null), _type).ShouldBeTrue();
        ItemOrdering.IsPlain(_list.Items, _type).ShouldBeFalse();
    }

    [Fact]
    public void A_list_is_plain_again_when_all_its_categories_are_deleted()
    {
        foreach (var category in _type.OrderedCategories)
        {
            _type.RemoveCategory(category.Id);
        }

        ItemOrdering.IsPlain(_list.Items, _type).ShouldBeTrue();
    }
}
