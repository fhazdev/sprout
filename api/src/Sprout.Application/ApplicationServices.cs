using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sprout.Application.Features.Access;
using Sprout.Application.Features.Browser;
using Sprout.Application.Features.Health;
using Sprout.Application.Features.Items;
using Sprout.Application.Features.Lists;
using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.Members;
using Sprout.Application.Features.Telemetry;
using Sprout.Application.Telemetry;

namespace Sprout.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddScoped<OperationLog>()
            .AddAccessFeature()
            .AddBrowserFeature()
            .AddHealthFeature()
            .AddItemsFeature()
            .AddListsFeature()
            .AddListTypesFeature()
            .AddMembersFeature()
            .AddTelemetryReport();

    /// <summary>What the daily telemetry job needs. The API does not use it, and could not read the logs.</summary>
    public static IServiceCollection AddTelemetryJob(this IServiceCollection services)
    {
        services.TryAddScoped<OperationLog>();
        return services.AddTelemetryCollection();
    }
}
