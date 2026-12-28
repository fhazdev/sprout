using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.ListTypes;

/// <param name="Categories">In their custom order.</param>
/// <param name="ListCount">How many lists use this type. It cannot be deleted until none do.</param>
/// <param name="IsDefault">The type to offer first for a new list.</param>
/// <param name="HasQuantities">Whether to show the quantity of items on lists of this type.</param>
public sealed record ListTypeResponse(
    Guid Id,
    string Name,
    string? Blurb,
    IReadOnlyList<CategoryResponse> Categories,
    int ListCount,
    bool IsDefault,
    bool HasQuantities)
{
    internal static ListTypeResponse From(ListType type, int listCount) => new(
        type.Id, type.Name, type.Blurb, CategoryResponse.FromType(type), listCount, type.IsDefault,
        type.HasQuantities);
}

/// <param name="Color">For dots and icons.</param>
/// <param name="Tint">For chip backgrounds.</param>
/// <param name="Deep">For chip text.</param>
public sealed record CategoryResponse(Guid Id, string Name, string Color, string Tint, string Deep)
{
    internal static IReadOnlyList<CategoryResponse> FromType(ListType type) =>
    [
        .. type.OrderedCategories.Select(category => new CategoryResponse(
            category.Id, category.Name, category.Swatch.Color, category.Swatch.Tint, category.Swatch.Deep)),
    ];
}
