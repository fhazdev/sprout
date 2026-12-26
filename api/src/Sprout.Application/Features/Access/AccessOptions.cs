namespace Sprout.Application.Features.Access;

public sealed class AccessOptions
{
    /// <summary>The app owner's address. They are always approved, and anyone they invite is approved too.</summary>
    public string OwnerEmail { get; set; } = string.Empty;
}
