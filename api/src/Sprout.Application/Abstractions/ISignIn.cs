namespace Sprout.Application.Abstractions;

/// <summary>What the sign-in provider knows about the caller, who may not have an account yet.</summary>
public interface ISignIn
{
    /// <summary>The caller's id at the provider.</summary>
    string Id { get; }

    /// <summary>Asks the provider for the caller's details. This is a network call.</summary>
    Task<SignInProfile> GetProfileAsync(CancellationToken ct);
}

public sealed record SignInProfile(string? Email, bool IsEmailVerified, string? Name);
