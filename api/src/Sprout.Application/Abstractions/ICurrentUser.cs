namespace Sprout.Application.Abstractions;

/// <summary>The approved person making the request.</summary>
public interface ICurrentUser
{
    Guid Id { get; }

    /// <summary>True for the person who runs this copy of Sprout, who can approve others.</summary>
    bool IsAppOwner { get; }
}
