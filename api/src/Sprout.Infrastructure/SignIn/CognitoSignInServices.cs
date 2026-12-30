using Amazon.CognitoIdentityProvider;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sprout.Application.Abstractions;

namespace Sprout.Infrastructure.SignIn;

internal static class CognitoSignInServices
{
    /// <summary>
    /// Accepts Cognito access tokens. The user pool's address and its app clients come from configuration, under
    /// Authentication:Schemes:Bearer, as Authority and ValidAudiences.
    /// </summary>
    public static IServiceCollection AddCognitoSignIn(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Keeps claims under the names Cognito gives them, such as "sub".
                options.MapInboundClaims = false;
                options.TokenValidationParameters.AudienceValidator = IsAccessTokenForSprout;
            });

        services.AddOptions<SignInOptions>().BindConfiguration("SignIn");
        services.AddHttpContextAccessor();

        // Only created when someone deletes their account, because it slows down a cold start.
        services.AddSingleton(new Lazy<IAmazonCognitoIdentityProvider>(() => new AmazonCognitoIdentityProviderClient()));
        services.AddHttpClient<ISignIn, CognitoSignIn>(client => client.Timeout = TimeSpan.FromSeconds(10));
        return services;
    }

    /// <summary>
    /// Cognito access tokens have no audience, so this checks the app client that asked for the token instead. It
    /// also refuses ID tokens, which are signed by the same keys but are meant for the app and not for the API.
    /// </summary>
    private static bool IsAccessTokenForSprout(
        IEnumerable<string> audiences, SecurityToken token, TokenValidationParameters parameters) =>
        token is JsonWebToken jwt
        && jwt.TryGetPayloadValue<string>("token_use", out var use)
        && use == "access"
        && jwt.TryGetPayloadValue<string>("client_id", out var clientId)
        && parameters.ValidAudiences?.Contains(clientId) == true;
}
