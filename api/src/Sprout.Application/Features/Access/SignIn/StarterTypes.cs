using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.Access.SignIn;

/// <summary>The list types a new account starts with.</summary>
internal static class StarterTypes
{
    public static IEnumerable<ListType> For(Guid ownerId) =>
    [
        ListType.Create(ownerId, "Default list", "Anything at all", isDefault: true),
        ListType.Create(
            ownerId, "Grocery list", "Aisles you shop in", hasQuantities: true,
            categories: ["Fresh produce", "Bread & bakery", "Dairy", "Meat & fish", "Pantry"]),
        ListType.Create(
            ownerId, "Movie & show list", "What to watch, sorted",
            categories: ["Films", "Series", "Documentary", "With the kids"]),
    ];
}
