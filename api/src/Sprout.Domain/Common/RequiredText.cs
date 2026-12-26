namespace Sprout.Domain.Common;

internal static class RequiredText
{
    /// <summary>Trims the text and checks that it is present and not too long.</summary>
    /// <param name="what">What the text is for, starting a sentence, such as "A category name".</param>
    public static string Normalise(string? text, string what, int maxLength)
    {
        // Postgres cannot store a null character, which JSON allows.
        var trimmed = text?.Replace("\0", "").Trim() ?? string.Empty;

        return trimmed.Length switch
        {
            0 => throw new DomainException($"{what} cannot be empty."),
            var length when length > maxLength =>
                throw new DomainException($"{what} cannot be longer than {maxLength} characters."),
            _ => trimmed,
        };
    }
}
