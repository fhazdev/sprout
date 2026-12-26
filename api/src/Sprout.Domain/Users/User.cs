using System.Text;
using Sprout.Domain.Common;

namespace Sprout.Domain.Users;

/// <summary>Someone with an account.</summary>
public sealed class User : Entity
{
    public const int MaxDisplayNameLength = 80;
    public const int MaxSignInIdLength = 128;

    private User() { }

    /// <summary>
    /// The person's id at the sign-in provider. It is only a link: everything else uses <see cref="Entity.Id"/>,
    /// so the provider can change.
    /// </summary>
    public string SignInId { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>Creates an account. Without a display name, it uses the first part of the address.</summary>
    public static User Create(string signInId, string email, string? displayName)
    {
        var normalised = EmailAddress.Normalise(email);

        return new User
        {
            SignInId = NormaliseSignInId(signInId),
            Email = normalised,
            DisplayName = string.IsNullOrWhiteSpace(displayName)
                ? Shorten(normalised.Split('@')[0])
                : Shorten(displayName.Trim()),
        };
    }

    /// <summary>Links the account to a new id at the sign-in provider.</summary>
    public void LinkSignIn(string signInId)
    {
        SignInId = NormaliseSignInId(signInId);
        Touch();
    }

    private static string NormaliseSignInId(string? signInId) =>
        RequiredText.Normalise(signInId, "A sign-in id", MaxSignInIdLength);

    // The name comes from Google, so a long one is shortened rather than refused.
    private static string Shorten(string name) =>
        string.Concat(name.EnumerateRunes().Take(MaxDisplayNameLength));
}
