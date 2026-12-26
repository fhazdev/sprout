using Sprout.Domain.Common;

namespace Sprout.Domain.Users;

/// <summary>An address on the allowlist. Only its owner can sign in, because Google verifies it.</summary>
public sealed class ApprovedEmail : Entity
{
    private ApprovedEmail() { }

    public string Email { get; private set; } = string.Empty;

    public static ApprovedEmail Create(string email) => new() { Email = EmailAddress.Normalise(email) };
}
