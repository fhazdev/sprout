namespace Sprout.Infrastructure.SignIn;

internal sealed class SignInOptions
{
    /// <summary>
    /// The user pool to delete people from when they delete their account. Only set on AWS, because local development
    /// uses dev's user pool.
    /// </summary>
    public string? UserPoolId { get; set; }
}
