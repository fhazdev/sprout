using Sprout.Domain.Lists;
using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.Access.SignIn;

/// <summary>Lists to try the app with. Only new local and dev accounts get them.</summary>
internal static class SampleLists
{
    public static IEnumerable<TodoList> For(Guid ownerId, IReadOnlyList<ListType> types, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        yield return Create(ownerId, "Weekend jobs", types.Single(type => type.IsDefault), now,
        [
            new("Water the plants", DueOn: today),
            new("Fix the garden gate", DueOn: today.AddDays(5)),
            new("Return library books", DueOn: today.AddDays(2)),
            new("Book a haircut", IsCompleted: true),
        ]);
        yield return Create(ownerId, "Movie night", types.Single(type => type.Name == "Movie & show list"), now,
        [
            new("A nature series", "Series"),
            new("Something animated", "With the kids"),
            new("That heist film", "Films"),
            new("The deep sea one", "Documentary"),
        ]);

        // Added out of category order, to show the sort at work.
        yield return Create(ownerId, "Weekly shop", types.Single(type => type.Name == "Grocery list"), now,
        [
            new("Pasta", "Pantry", Quantity: 2),
            new("Bananas", "Fresh produce", Quantity: 6),
            new("Oat milk", "Dairy"),
            new("Sourdough loaf", "Bread & bakery"),
            new("Spinach", "Fresh produce"),
            new("Birthday candles"),
            new("Cheddar", "Dairy", IsCompleted: true),
        ]);
    }

    private static TodoList Create(
        Guid ownerId, string name, ListType type, DateTimeOffset now, IEnumerable<SampleItem> samples)
    {
        var list = TodoList.Create(ownerId, name, type.Id);
        foreach (var sample in samples)
        {
            var categoryId = sample.Category is { } wanted
                ? type.Categories.Single(category => category.Name == wanted).Id
                : (Guid?)null;
            var item = list.AddItem(sample.Text, categoryId, sample.DueOn, ownerId);
            item.SetQuantity(sample.Quantity);
            item.SetCompleted(sample.IsCompleted, ownerId, now);
        }

        return list;
    }

    private sealed record SampleItem(
        string Text, string? Category = null, DateOnly? DueOn = null, int Quantity = 1, bool IsCompleted = false);
}
