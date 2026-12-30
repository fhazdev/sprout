namespace Sprout.Application.Abstractions;

/// <summary>What the sign-in provider knows about the caller, who may not have an account yet.</summary>
public interface ISignIn
{
    /// <summary>The caller's id at the provider.</summary>
    string Id { get; }

    /// <summary>Asks the provider for the caller's details. This is a network call.</summary>
    /// <exception cref="NotSignedInException">The provider no longer accepts the caller's token.</exception>
    /// <exception cref="SignInUnavailableException">The provider did not answer properly.</exception>
    Task<SignInProfile> GetProfileAsync(CancellationToken ct);

    /// <summary>
    /// Deletes what the provider knows about the caller. It is safe to repeat. Does nothing where this copy of Sprout
    /// shares its provider with another, such as on your own computer.
    /// </summary>
    /// <exception cref="SignInUnavailableException">The provider did not answer properly.</exception>
    Task DeleteAsync(CancellationToken ct);
}

public sealed record SignInProfile(string? Email, bool IsEmailVerified, string? Name);
