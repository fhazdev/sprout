using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Health.CheckDatabase;

namespace Sprout.Application.Features.Health;

internal static class HealthFeature
{
    public static IServiceCollection AddHealthFeature(this IServiceCollection services) =>
        services.AddQueryHandler<CheckDatabaseQuery, bool, CheckDatabaseHandler>();
}
