using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sprout.Application.Abstractions;
using Sprout.Infrastructure.Persistence;
using Sprout.Infrastructure.SignIn;
using Sprout.Infrastructure.Telemetry;

namespace Sprout.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services.AddDatabase().AddCognitoSignIn();

    /// <summary>What the daily telemetry job needs. It has no sign-in.</summary>
    public static IServiceCollection AddTelemetryJobInfrastructure(this IServiceCollection services) =>
        services.AddDatabase().AddTelemetrySources();

    private static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        services.AddOptions<TelemetryOptions>().BindConfiguration("Telemetry");
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<SetEntityTimes>();
        services.AddScoped<QueryLog>();
        services.AddScoped<ConnectionLog>();
        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("Sprout")
                ?? throw new InvalidOperationException("The connection string 'Sprout' is not configured.");

            options
                .UseNpgsql(connectionString)
                .AddInterceptors(
                    provider.GetRequiredService<SetEntityTimes>(),
                    provider.GetRequiredService<QueryLog>(),
                    provider.GetRequiredService<ConnectionLog>());
        });
        return services
            .AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>())
            .AddScoped<IDatabaseStats, DatabaseStats>();
    }
}
