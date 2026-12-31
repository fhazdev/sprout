using Sprout.Domain.Common;
using Sprout.Domain.Lists;

namespace Sprout.UnitTests.Lists;

public sealed class TodoItemTests
{
    private static readonly Guid _owner = Guid.CreateVersion7();
    private static readonly DateTimeOffset _now = new(2027, 1, 15, 10, 30, 0, TimeSpan.Zero);

    private readonly TodoItem _item = TodoList.Create(_owner, "Groceries", Guid.CreateVersion7())
        .AddItem(" Lettuce ", null, null, _owner);

    [Fact]
    public void A_new_item_is_open_with_a_quantity_of_one()
    {
        _item.Text.ShouldBe("Lettuce");
        _item.IsCompleted.ShouldBeFalse();
        _item.Quantity.ShouldBe(1);
    }

    [Fact]
    public void Ticking_an_item_records_who_and_when_and_unticking_clears_it()
    {
        _item.SetCompleted(true, _owner, _now);

        _item.IsCompleted.ShouldBeTrue();
        _item.CompletedAt.ShouldBe(_now);
        _item.CompletedBy.ShouldBe(_owner);

        _item.SetCompleted(false, _owner, _now);

        _item.IsCompleted.ShouldBeFalse();
        _item.CompletedAt.ShouldBeNull();
        _item.CompletedBy.ShouldBeNull();
    }

    [Fact]
    public void Ticking_an_item_twice_keeps_the_first_person_and_time()
    {
        _item.SetCompleted(true, _owner, _now);

        _item.SetCompleted(true, Guid.CreateVersion7(), _now.AddMinutes(1));

        (_item.CompletedBy, _item.CompletedAt).ShouldBe((_owner, _now));
    }

    [Fact]
    public void Editing_replaces_the_text_category_and_date()
    {
        var category = Guid.CreateVersion7();
        var date = new DateOnly(2027, 1, 15);

        _item.Edit(" Rocket ", category, date);
        (_item.Text, _item.CategoryId, _item.DueOn).ShouldBe(("Rocket", category, date));

        _item.ClearCategory();
        (_item.Text, _item.CategoryId, _item.DueOn).ShouldBe(("Rocket", null, date));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void An_item_needs_text(string text) =>
        Should.Throw<DomainException>(() => _item.Edit(text, null, null));

    [Fact]
    public void Item_text_has_a_limit() =>
        Should.Throw<DomainException>(() => _item.Edit(new string('a', TodoItem.MaxTextLength + 1), null, null));

    [Theory]
    [InlineData(1)]
    [InlineData(999)]
    public void A_quantity_within_the_limits_is_kept(int quantity)
    {
        _item.SetQuantity(quantity);

        _item.Quantity.ShouldBe(quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000)]
    public void A_quantity_outside_the_limits_changes_nothing(int quantity)
    {
        _item.SetQuantity(4);

        Should.Throw<DomainException>(() => _item.SetQuantity(quantity));

        _item.Quantity.ShouldBe(4);
    }
}
