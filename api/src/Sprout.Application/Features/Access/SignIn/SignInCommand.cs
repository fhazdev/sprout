using Sprout.Domain.Users;

namespace Sprout.Application.Features.Access.SignIn;

/// <summary>Returns the caller's account, and creates it the first time.</summary>
public sealed record SignInCommand : ICommand<SignInResponse>;

public sealed record SignInResponse(
    Guid Id, string Email, string DisplayName, string Initials, string AvatarColor, bool IsAppOwner)
{
    internal static SignInResponse From(User user, bool isAppOwner) => new(
        user.Id,
        user.Email,
        user.DisplayName,
        Avatar.InitialsFor(user.DisplayName),
        Avatar.ColorFor(user.Email),
        isAppOwner);
}
