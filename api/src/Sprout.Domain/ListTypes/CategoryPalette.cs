namespace Sprout.Domain.ListTypes;

/// <summary>A category's colours: solid for dots and icons, tint for chip backgrounds, deep for chip text.</summary>
public readonly record struct Swatch(string Color, string Tint, string Deep);

/// <summary>The design's six category colours. New categories take the next one, then start again.</summary>
public static class CategoryPalette
{
    public static IReadOnlyList<Swatch> Swatches { get; } =
    [
        new("#c67139", "#ffe1d0", "#8c491a"),
        new("#7a8a5e", "#e1eecc", "#56633f"),
        new("#b2622d", "#fff2eb", "#643312"),
        new("#82796a", "#eee7db", "#474238"),
        new("#f6a06b", "#fff2eb", "#8c491a"),
        new("#56633f", "#f0fae1", "#272e1b"),
    ];
}
