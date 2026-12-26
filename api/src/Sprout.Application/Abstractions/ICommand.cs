namespace Sprout.Application.Abstractions;

/// <summary>A request to change something, with nothing to return.</summary>
public interface ICommand;

/// <summary>A request to change something, which returns a result.</summary>
public interface ICommand<TResult>;

public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    Task Handle(TCommand command, CancellationToken ct = default);
}

public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken ct = default);
}
