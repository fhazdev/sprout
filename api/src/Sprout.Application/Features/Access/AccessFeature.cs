using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Access.DeleteAccount;
using Sprout.Application.Features.Access.GetAccount;
using Sprout.Application.Features.Access.SignIn;

namespace Sprout.Application.Features.Access;

internal static class AccessFeature
{
    public static IServiceCollection AddAccessFeature(this IServiceCollection services) =>
        services
            .AddScoped<Allowlist>()
            .AddQueryHandler<GetAccountQuery, AccountResponse?, GetAccountHandler>()
            .AddCommandHandler<SignInCommand, SignInResponse, SignInHandler>()
            .AddCommandHandler<DeleteAccountCommand, DeleteAccountHandler>();
}
