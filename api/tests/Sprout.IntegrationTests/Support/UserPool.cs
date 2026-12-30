using System.Collections.Concurrent;
using Amazon;
using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;
using Amazon.Runtime;

namespace Sprout.IntegrationTests.Support;

/// <summary>Stands in for the part of Cognito that deletes people, which uses AWS access and not their token.</summary>
public sealed class UserPool() : AmazonCognitoIdentityProviderClient(new AnonymousAWSCredentials(), RegionEndpoint.USWest2)
{
    public const string Id = "test-pool";

    private readonly ConcurrentDictionary<string, Exception> _failures = [];

    /// <summary>The usernames that were deleted, in order.</summary>
    public ConcurrentQueue<string> Deleted { get; } = [];

    /// <summary>Makes deleting this person go wrong, once.</summary>
    public void Fail(string username, Exception exception) => _failures[username] = exception;

    public override Task<AdminDeleteUserResponse> AdminDeleteUserAsync(
        AdminDeleteUserRequest request, CancellationToken cancellationToken = default)
    {
        request.UserPoolId.ShouldBe(Id);
        if (_failures.TryRemove(request.Username, out var exception))
        {
            throw exception;
        }

        Deleted.Enqueue(request.Username);
        return Task.FromResult(new AdminDeleteUserResponse());
    }
}
