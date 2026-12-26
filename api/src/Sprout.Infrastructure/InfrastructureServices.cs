using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Abstractions;
using Sprout.Infrastructure.Persistence;
using Sprout.Infrastructure.SignIn;
using Sprout.Infrastructure.Telemetry;

namespace Sprout.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<TelemetryOptions>().BindConfiguration("Telemetry");
        services.AddScoped<QueryLog>();
        services.AddScoped<ConnectionLog>();
        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("Sprout")
                ?? throw new InvalidOperationException("The connection string 'Sprout' is not configured.");

            options
                .UseNpgsql(connectionString)
                .AddInterceptors(
                    provider.GetRequiredService<QueryLog>(), provider.GetRequiredService<ConnectionLog>());
        });
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        return services.AddCognitoSignIn();
    }
}
