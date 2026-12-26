using System.Net.Mail;
using Microsoft.AspNetCore.Authorization;
using Sprout.Application.Features.Access;

namespace Sprout.Api.Access;

internal static class AccessServices
{
    /// <summary>
    /// Every endpoint needs an approved account, unless it says otherwise. RequireAuthorization() asks only for a
    /// signed-in caller, and AllowAnonymous() asks for nothing.
    /// </summary>
    public static IServiceCollection AddAccess(this IServiceCollection services)
    {
        services.AddOptions<AccessOptions>()
            .BindConfiguration("Access")
            .Validate(
                options => IsPlainAddress(options.OwnerEmail),
                "Set Access:OwnerEmail to the app owner's email address.")
            .ValidateOnStart();

        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<CurrentUser>());
        services.AddScoped<IAuthorizationHandler, ApprovedAccountHandler>();
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new ApprovedAccountRequirement())
                .Build());

        return services;
    }

    /// <summary>Refuses a name with an address, such as "Maya &lt;maya@example.com&gt;", which would never match.</summary>
    private static bool IsPlainAddress(string text) =>
        MailAddress.TryCreate(text, out var parsed) && parsed.Address == text.Trim();
}
