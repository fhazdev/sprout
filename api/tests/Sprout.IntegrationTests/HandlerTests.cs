using Microsoft.Extensions.DependencyInjection;
using Sprout.Application;
using Sprout.Application.Abstractions;

namespace Sprout.IntegrationTests;

/// <summary>Handlers and validators are registered by hand, so this checks that none was forgotten.</summary>
public sealed class HandlerTests(SproutApi api)
{
    private static readonly string[] _registered =
        [typeof(ICommandHandler<>).Name, typeof(ICommandHandler<,>).Name, typeof(IQueryHandler<,>).Name, "IValidator`1"];

    [Fact]
    public void Every_handler_and_validator_is_registered()
    {
        using var scope = api.Services.CreateScope();
        var services = typeof(ApplicationServices).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(type => type.GetInterfaces().Where(service => _registered.Contains(service.Name)))
            .Distinct()
            .ToList();

        services.Count.ShouldBeGreaterThan(20);
        services.ShouldAllBe(service => scope.ServiceProvider.GetService(service) != null);
    }
}
