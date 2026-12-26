using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Abstractions;
using Sprout.Infrastructure.Persistence;
using Sprout.Infrastructure.SignIn;

namespace Sprout.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("Sprout")
                ?? throw new InvalidOperationException("The connection string 'Sprout' is not configured.");

            options.UseNpgsql(connectionString);
        });
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        return services.AddCognitoSignIn();
    }
}
