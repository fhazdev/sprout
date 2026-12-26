using Sprout.Domain.Common;

namespace Sprout.Domain.ListTypes;

/// <summary>One category of a <see cref="ListType"/>.</summary>
public sealed class Category : Entity
{
    public const int MaxNameLength = 60;

    private Category() { }

    internal Category(Guid listTypeId, string name, int paletteIndex, int position)
    {
        ListTypeId = listTypeId;
        Name = name;
        PaletteIndex = paletteIndex;
        Position = position;
    }

    public Guid ListTypeId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Index into <see cref="CategoryPalette.Swatches"/>. It stays the same when categories are re-ordered.</summary>
    public int PaletteIndex { get; private set; }

    /// <summary>Position within the type, from zero. This is the custom sort order.</summary>
    public int Position { get; private set; }

    public Swatch Swatch => CategoryPalette.Swatches[PaletteIndex];

    internal static string NormaliseName(string? name) =>
        RequiredText.Normalise(name, "A category name", MaxNameLength);

    internal void Rename(string name)
    {
        Name = name;
        Touch();
    }

    internal void MoveTo(int position)
    {
        if (Position == position)
        {
            return;
        }

        Position = position;
        Touch();
    }
}
