using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Sprout.IntegrationTests.Support;

/// <summary>
/// Stands in for Cognito, so that the real token checks run in tests. It answers the same three requests: where
/// things are, the public keys, and who a token belongs to.
/// </summary>
public sealed class SignInProvider : HttpMessageHandler
{
    public const string Authority = "https://sign-in.test/pool";
    public const string ClientId = "sprout-web";

    private static readonly RsaSecurityKey _key = new(RSA.Create(2048)) { KeyId = "test" };

    private readonly Dictionary<string, object> _users = [];
    private readonly Dictionary<string, Func<HttpResponseMessage>> _failures = [];
    private readonly Lock _lock = new();

    /// <summary>Adds someone who can sign in. Cognito sends "email_verified" as text.</summary>
    public void Add(string signInId, string? email, string? name, object? emailVerified = null)
    {
        lock (_lock)
        {
            _users[signInId] = new { sub = signInId, email, name, email_verified = emailVerified ?? "true" };
        }
    }

    /// <summary>Makes the request for this person's details go wrong.</summary>
    public void Fail(string signInId, Func<HttpResponseMessage> respond)
    {
        lock (_lock)
        {
            _failures[signInId] = respond;
        }
    }

    /// <summary>Cognito's own name for someone from Google, which is not the same as their sign-in id.</summary>
    public static string UsernameFor(string signInId) => $"Google_{signInId}";

    public static string TokenFor(
        string signInId,
        string issuer = Authority,
        string clientId = ClientId,
        string use = "access",
        TimeSpan? validFor = null,
        SecurityKey? key = null)
    {
        var expires = DateTime.UtcNow + (validFor ?? TimeSpan.FromHours(1));
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            IssuedAt = expires.AddHours(-2),
            NotBefore = expires.AddHours(-2),
            Expires = expires,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = signInId,
                ["username"] = UsernameFor(signInId),
                ["client_id"] = clientId,
                ["token_use"] = use,
            },
            SigningCredentials = new SigningCredentials(key ?? _key, SecurityAlgorithms.RsaSha256),
        });
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
        Task.FromResult(request.RequestUri!.AbsoluteUri switch
        {
            $"{Authority}/.well-known/openid-configuration" => Json(new
            {
                issuer = Authority,
                jwks_uri = $"{Authority}/keys",
                userinfo_endpoint = $"{Authority}/user-info",
            }),
            $"{Authority}/keys" => Json(new { keys = new[] { PublicKey() } }),
            $"{Authority}/user-info" => UserFor(request.Headers.Authorization!.Parameter!),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

    private HttpResponseMessage UserFor(string token)
    {
        var signInId = new JsonWebToken(token).Subject;
        lock (_lock)
        {
            return _failures.TryGetValue(signInId, out var respond) ? respond() : Json(_users[signInId]);
        }
    }

    private static object PublicKey()
    {
        var key = JsonWebKeyConverter.ConvertFromRSASecurityKey(_key);
        return new { kty = key.Kty, kid = key.Kid, n = key.N, e = key.E, use = "sig", alg = "RS256" };
    }

    private static HttpResponseMessage Json(object body) => new() { Content = JsonContent.Create(body) };
}
