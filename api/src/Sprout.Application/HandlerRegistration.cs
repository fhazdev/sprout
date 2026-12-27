using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Decorators;
using Sprout.Application.Telemetry;

namespace Sprout.Application;

/// <summary>Registers handlers together with their decorators. Logging is outermost, then validation.</summary>
internal static class HandlerRegistration
{
    public static IServiceCollection AddCommandHandler<TCommand, THandler>(this IServiceCollection services)
        where TCommand : ICommand
        where THandler : class, ICommandHandler<TCommand> =>
        services
            .AddScoped<THandler>()
            .AddScoped<ICommandHandler<TCommand>>(provider => new LoggingDecorator<TCommand>(
                new ValidationDecorator<TCommand>(
                    provider.GetRequiredService<THandler>(), provider.GetServices<IValidator<TCommand>>()),
                provider.GetRequiredService<OperationLog>()));

    public static IServiceCollection AddCommandHandler<TCommand, TResult, THandler>(this IServiceCollection services)
        where TCommand : ICommand<TResult>
        where THandler : class, ICommandHandler<TCommand, TResult> =>
        services
            .AddScoped<THandler>()
            .AddScoped<ICommandHandler<TCommand, TResult>>(provider => new LoggingDecorator<TCommand, TResult>(
                new ValidationDecorator<TCommand, TResult>(
                    provider.GetRequiredService<THandler>(), provider.GetServices<IValidator<TCommand>>()),
                provider.GetRequiredService<OperationLog>()));

    public static IServiceCollection AddQueryHandler<TQuery, TResult, THandler>(this IServiceCollection services)
        where TQuery : IQuery<TResult>
        where THandler : class, IQueryHandler<TQuery, TResult> =>
        services
            .AddScoped<THandler>()
            .AddScoped<IQueryHandler<TQuery, TResult>>(provider => new QueryLoggingDecorator<TQuery, TResult>(
                provider.GetRequiredService<THandler>(), provider.GetRequiredService<OperationLog>()));

    public static IServiceCollection AddValidator<TCommand, TValidator>(this IServiceCollection services)
        where TValidator : class, IValidator<TCommand> =>
        services.AddSingleton<IValidator<TCommand>, TValidator>();
}
