using System.Text;

namespace Sprout.Domain.Users;

/// <summary>The circle that stands for a person: up to two initials on a colour.</summary>
public static class Avatar
{
    private static readonly string[] _colors = ["#c67139", "#7a8a5e", "#82796a", "#b2622d", "#56633f", "#f6a06b"];

    /// <summary>The first letters of the first two words, or the first two letters of a single word.</summary>
    /// <param name="name">A display name, or an email address if there is no name.</param>
    public static string InitialsFor(string name)
    {
        // Whole letters rather than chars, because half of an emoji cannot be stored.
        var words = name.Split('@')[0]
            .Split([' ', '.', '-', '_'], StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.EnumerateRunes().Where(Rune.IsLetterOrDigit).ToArray())
            .Where(letters => letters.Length > 0)
            .ToArray();

        var initials = words switch
        {
            [] => "?",
            [var only] => string.Concat(only.Take(2)),
            [var first, var second, ..] => $"{first[0]}{second[0]}",
        };

        return initials.ToUpperInvariant();
    }

    /// <summary>A colour that is always the same for the same address.</summary>
    public static string ColorFor(string email)
    {
        var hash = email.Aggregate(17u, (hash, character) => unchecked((hash * 31) + character));
        return _colors[hash % (uint)_colors.Length];
    }
}
