using Sprout.Application.Telemetry;

namespace Sprout.Application.Decorators;

/// <summary>Logs a command, including one that validation refuses.</summary>
internal sealed class LoggingDecorator<TCommand>(ICommandHandler<TCommand> inner, OperationLog log)
    : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    public Task Handle(TCommand command, CancellationToken ct = default) =>
        log.RunAsync<TCommand, bool>(async () =>
        {
            await inner.Handle(command, ct);
            return true;
        });
}

/// <inheritdoc cref="LoggingDecorator{TCommand}" />
internal sealed class LoggingDecorator<TCommand, TResult>(ICommandHandler<TCommand, TResult> inner, OperationLog log)
    : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public Task<TResult> Handle(TCommand command, CancellationToken ct = default) =>
        log.RunAsync<TCommand, TResult>(() => inner.Handle(command, ct));
}

/// <summary>Logs a query.</summary>
internal sealed class QueryLoggingDecorator<TQuery, TResult>(IQueryHandler<TQuery, TResult> inner, OperationLog log)
    : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public Task<TResult> Handle(TQuery query, CancellationToken ct = default) =>
        log.RunAsync<TQuery, TResult>(() => inner.Handle(query, ct));
}
