using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Sprout.Application.Abstractions;

namespace Sprout.Infrastructure.SignIn;

/// <summary>Reads the caller's id from their access token, and their details from Cognito.</summary>
internal sealed class CognitoSignIn(
    HttpClient http, IHttpContextAccessor accessor, IOptionsMonitor<JwtBearerOptions> options) : ISignIn
{
    private HttpContext Context =>
        accessor.HttpContext ?? throw new InvalidOperationException("There is no request to sign in.");

    public string Id =>
        Context.User.FindFirst("sub")?.Value
        ?? throw new InvalidOperationException("The caller has not signed in.");

    /// <summary>Access tokens hold no email, so this asks Cognito for it, using the caller's own token.</summary>
    public async Task<SignInProfile> GetProfileAsync(CancellationToken ct)
    {
        var provider = await options.Get(JwtBearerDefaults.AuthenticationScheme)
            .ConfigurationManager!.GetConfigurationAsync(ct);
        using var request = new HttpRequestMessage(HttpMethod.Get, provider.UserInfoEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme, await Context.GetTokenAsync("access_token"));

        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var user = await response.Content.ReadFromJsonAsync<UserInfo>(ct);

        return new SignInProfile(user!.Email, IsTrue(user.EmailVerified), user.Name);
    }

    /// <summary>Cognito sends this as text, although the standard says it is a boolean.</summary>
    private static bool IsTrue(JsonElement value) =>
        value.ValueKind == JsonValueKind.True
        || (value.ValueKind == JsonValueKind.String && value.ValueEquals("true"));

    private sealed record UserInfo(
        string? Email, [property: JsonPropertyName("email_verified")] JsonElement EmailVerified, string? Name);
}
