using FluentValidation.Results;

namespace Sprout.Application.Errors;

/// <summary>It does not exist, or the caller is not allowed to know that it does.</summary>
/// <param name="what">What is missing, starting a sentence, such as "That list".</param>
public sealed class NotFoundException(string what) : Exception($"{what} could not be found.");

public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>The caller has signed in, but is not on the allowlist or has no account.</summary>
public sealed class NotApprovedException() : Exception("This account has not been approved to use Sprout.");

/// <summary>The sign-in provider no longer accepts the caller's token.</summary>
public sealed class NotSignedInException() : Exception("Please sign in again.");

/// <summary>The sign-in provider did not answer properly.</summary>
public sealed class SignInUnavailableException(Exception? innerException = null)
    : Exception("The sign-in service is not working at the moment. Try again shortly.", innerException);

public sealed class ConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);

internal static class FieldError
{
    /// <summary>A problem with one field that only a handler can find.</summary>
    public static ValidationException For(string field, string message) => new([new ValidationFailure(field, message)]);
}
