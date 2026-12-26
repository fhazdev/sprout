using Sprout.Domain.Common;

namespace Sprout.Domain.Users;

public static class EmailAddress
{
    public const int MaxLength = 256;

    /// <summary>Trims and lower-cases an address, so that the same address always matches.</summary>
    public static string Normalise(string? email) =>
        RequiredText.Normalise(email, "An email address", MaxLength).ToLowerInvariant();
}
