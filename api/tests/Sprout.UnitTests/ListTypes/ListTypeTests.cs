using Sprout.Domain.Common;
using Sprout.Domain.ListTypes;

namespace Sprout.UnitTests.ListTypes;

public sealed class ListTypeTests
{
    private static ListType Grocery(params string[] categories) =>
        ListType.Create(Guid.CreateVersion7(), "Grocery list", categories: categories);

    private static IEnumerable<string> Names(ListType type) => type.OrderedCategories.Select(category => category.Name);

    private static IEnumerable<int> Positions(ListType type) =>
        type.OrderedCategories.Select(category => category.Position);

    [Fact]
    public void A_new_type_has_no_categories() => Grocery().Categories.ShouldBeEmpty();

    [Fact]
    public void Names_and_descriptions_are_trimmed()
    {
        var type = ListType.Create(Guid.CreateVersion7(), "  Reading list ", " Books ");

        type.Name.ShouldBe("Reading list");
        type.Blurb.ShouldBe("Books");
    }

    [Fact]
    public void A_blank_description_is_dropped() =>
        ListType.Create(Guid.CreateVersion7(), "Reading list", "  ").Blurb.ShouldBeNull();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void A_type_needs_a_name(string? name)
    {
        Should.Throw<DomainException>(() => ListType.Create(Guid.CreateVersion7(), name!));
        Should.Throw<DomainException>(() => Grocery().Rename(name!));
    }

    [Fact]
    public void A_name_can_be_as_long_as_the_limit_but_no_longer()
    {
        var type = Grocery();

        type.Rename(new string('a', ListType.MaxNameLength));

        Should.Throw<DomainException>(() => type.Rename(new string('a', ListType.MaxNameLength + 1)));
    }

    [Fact]
    public void Categories_take_the_next_colour_and_start_again_after_six()
    {
        var type = Grocery("A", "B", "C", "D", "E", "F", "G");

        type.OrderedCategories.Select(category => category.PaletteIndex).ShouldBe([0, 1, 2, 3, 4, 5, 0]);
        type.OrderedCategories[6].Swatch.ShouldBe(type.OrderedCategories[0].Swatch);
    }

    [Fact]
    public void Two_categories_cannot_share_a_name_even_with_different_capitals()
    {
        var type = Grocery("Dairy", "Bakery");

        Should.Throw<DomainException>(() => type.AddCategory(" dairy ")).Message.ShouldContain("already a category");
        Should.Throw<DomainException>(() => type.RenameCategory(type.OrderedCategories[1].Id, "DAIRY"));
    }

    [Fact]
    public void A_category_can_change_the_capitals_in_its_own_name()
    {
        var type = Grocery("dairy");

        type.RenameCategory(type.Categories[0].Id, "Dairy");

        Names(type).ShouldBe(["Dairy"]);
    }

    [Fact]
    public void Moving_a_category_swaps_it_with_its_neighbour()
    {
        var type = Grocery("Produce", "Bakery", "Dairy");

        type.MoveCategoryUp(type.OrderedCategories[1].Id);
        Names(type).ShouldBe(["Bakery", "Produce", "Dairy"]);

        type.MoveCategoryDown(type.OrderedCategories[1].Id);
        Names(type).ShouldBe(["Bakery", "Dairy", "Produce"]);
        Positions(type).ShouldBe([0, 1, 2]);
    }

    [Fact]
    public void Moving_past_either_end_does_nothing()
    {
        var type = Grocery("Produce", "Bakery");

        type.MoveCategoryUp(type.OrderedCategories[0].Id);
        type.MoveCategoryDown(type.OrderedCategories[1].Id);

        Names(type).ShouldBe(["Produce", "Bakery"]);
    }

    [Fact]
    public void A_category_keeps_its_colour_when_it_moves()
    {
        var type = Grocery("Produce", "Bakery");
        var bakery = type.OrderedCategories[1];
        var swatch = bakery.Swatch;

        type.MoveCategoryUp(bakery.Id);

        type.OrderedCategories[0].ShouldBe(bakery);
        bakery.Swatch.ShouldBe(swatch);
    }

    [Fact]
    public void Removing_a_category_closes_the_gap()
    {
        var type = Grocery("Produce", "Bakery", "Dairy");

        type.RemoveCategory(type.OrderedCategories[0].Id);

        Names(type).ShouldBe(["Bakery", "Dairy"]);
        Positions(type).ShouldBe([0, 1]);
    }

    [Fact]
    public void The_last_category_can_be_removed()
    {
        var type = Grocery("Fiction");

        type.RemoveCategory(type.Categories[0].Id);

        type.Categories.ShouldBeEmpty();
    }

    [Fact]
    public void A_category_from_another_type_is_refused()
    {
        var type = Grocery("Produce");
        var other = Grocery("Produce").Categories[0].Id;

        Should.Throw<DomainException>(() => type.RenameCategory(other, "Fruit"));
        Should.Throw<DomainException>(() => type.MoveCategoryUp(other));
        Should.Throw<DomainException>(() => type.RemoveCategory(other));
    }
}
