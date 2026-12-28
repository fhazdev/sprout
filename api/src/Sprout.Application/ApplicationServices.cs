using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Access;
using Sprout.Application.Features.Health;
using Sprout.Application.Features.Items;
using Sprout.Application.Features.Lists;
using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.Members;
using Sprout.Application.Telemetry;

namespace Sprout.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddScoped<OperationLog>()
            .AddAccessFeature()
            .AddHealthFeature()
            .AddItemsFeature()
            .AddListsFeature()
            .AddListTypesFeature()
            .AddMembersFeature();
}
