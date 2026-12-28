using Sprout.Domain.Common;

namespace Sprout.Domain.ListTypes;

/// <summary>
/// A kind of list, such as "Grocery list", owned by one person. It owns an ordered set of categories, and
/// that order sorts every list of the type.
/// </summary>
public sealed class ListType : Entity
{
    public const int MaxNameLength = 80;
    public const int MaxBlurbLength = 120;

    private readonly List<Category> _categories = [];

    private ListType() { }

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Optional short line under the name.</summary>
    public string? Blurb { get; private set; }

    /// <summary>The type offered first for a new list. The database allows one per person.</summary>
    public bool IsDefault { get; private set; }

    /// <summary>Whether items on lists of this type show a quantity. Turning it off keeps the quantities.</summary>
    public bool HasQuantities { get; private set; }

    /// <summary>The categories in the order they were loaded. Use <see cref="OrderedCategories"/> to show them.</summary>
    public IReadOnlyList<Category> Categories => _categories;

    public IReadOnlyList<Category> OrderedCategories => [.. _categories.OrderBy(category => category.Position)];

    /// <summary>Creates a type. With no categories, its lists are plain checklists.</summary>
    public static ListType Create(
        Guid ownerId, string name, string? blurb = null, bool isDefault = false, bool hasQuantities = false,
        params IEnumerable<string> categories)
    {
        var type = new ListType
        {
            OwnerId = ownerId,
            Name = NormaliseName(name),
            Blurb = string.IsNullOrWhiteSpace(blurb)
                ? null
                : RequiredText.Normalise(blurb, "A list type description", MaxBlurbLength),
            IsDefault = isDefault,
            HasQuantities = hasQuantities,
        };

        foreach (var category in categories)
        {
            type.AddCategory(category);
        }

        return type;
    }

    public void Rename(string name)
    {
        Name = NormaliseName(name);
        Touch();
    }

    public void SetHasQuantities(bool hasQuantities)
    {
        HasQuantities = hasQuantities;
        Touch();
    }

    public Category AddCategory(string name)
    {
        var normalised = Category.NormaliseName(name);
        RequireUnusedName(normalised);

        var category = new Category(
            Id, normalised, _categories.Count % CategoryPalette.Swatches.Count, _categories.Count);
        _categories.Add(category);
        Touch();
        return category;
    }

    public void RenameCategory(Guid categoryId, string name)
    {
        var category = RequireCategory(categoryId);
        var normalised = Category.NormaliseName(name);
        RequireUnusedName(normalised, except: category);

        category.Rename(normalised);
        Touch();
    }

    /// <summary>Removes a category. Clear it from any items first, or the database refuses the change.</summary>
    public void RemoveCategory(Guid categoryId)
    {
        _categories.Remove(RequireCategory(categoryId));
        Renumber(OrderedCategories);
        Touch();
    }

    /// <summary>Moves a category one place up. Does nothing if it is already first.</summary>
    public void MoveCategoryUp(Guid categoryId) => MoveCategory(categoryId, -1);

    /// <summary>Moves a category one place down. Does nothing if it is already last.</summary>
    public void MoveCategoryDown(Guid categoryId) => MoveCategory(categoryId, 1);

    public Category? FindCategory(Guid categoryId) => _categories.Find(category => category.Id == categoryId);

    private void MoveCategory(Guid categoryId, int offset)
    {
        var category = RequireCategory(categoryId);
        var ordered = OrderedCategories.ToList();
        var from = ordered.IndexOf(category);
        var to = from + offset;

        if (to < 0 || to >= ordered.Count)
        {
            return;
        }

        (ordered[from], ordered[to]) = (ordered[to], ordered[from]);
        Renumber(ordered);
        Touch();
    }

    private static void Renumber(IReadOnlyList<Category> ordered)
    {
        for (var position = 0; position < ordered.Count; position++)
        {
            ordered[position].MoveTo(position);
        }
    }

    private Category RequireCategory(Guid categoryId) =>
        FindCategory(categoryId) ?? throw new DomainException("That category is not on this list type.");

    private void RequireUnusedName(string name, Category? except = null)
    {
        if (_categories.Exists(category =>
            category != except && string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"\"{name}\" is already a category on {Name}.");
        }
    }

    private static string NormaliseName(string? name) =>
        RequiredText.Normalise(name, "A list type name", MaxNameLength);
}
