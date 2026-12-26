using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Decorators;

namespace Sprout.Application;

/// <summary>Registers handlers together with their decorators.</summary>
internal static class HandlerRegistration
{
    public static IServiceCollection AddCommandHandler<TCommand, THandler>(this IServiceCollection services)
        where TCommand : ICommand
        where THandler : class, ICommandHandler<TCommand> =>
        services
            .AddScoped<THandler>()
            .AddScoped<ICommandHandler<TCommand>>(provider => new ValidationDecorator<TCommand>(
                provider.GetRequiredService<THandler>(), provider.GetServices<IValidator<TCommand>>()));

    public static IServiceCollection AddCommandHandler<TCommand, TResult, THandler>(this IServiceCollection services)
        where TCommand : ICommand<TResult>
        where THandler : class, ICommandHandler<TCommand, TResult> =>
        services
            .AddScoped<THandler>()
            .AddScoped<ICommandHandler<TCommand, TResult>>(provider => new ValidationDecorator<TCommand, TResult>(
                provider.GetRequiredService<THandler>(), provider.GetServices<IValidator<TCommand>>()));

    public static IServiceCollection AddQueryHandler<TQuery, TResult, THandler>(this IServiceCollection services)
        where TQuery : IQuery<TResult>
        where THandler : class, IQueryHandler<TQuery, TResult> =>
        services.AddScoped<IQueryHandler<TQuery, TResult>, THandler>();

    public static IServiceCollection AddValidator<TCommand, TValidator>(this IServiceCollection services)
        where TValidator : class, IValidator<TCommand> =>
        services.AddSingleton<IValidator<TCommand>, TValidator>();
}
