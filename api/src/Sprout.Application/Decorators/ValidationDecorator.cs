namespace Sprout.Application.Decorators;

/// <summary>Validates a command before its handler runs.</summary>
internal sealed class ValidationDecorator<TCommand>(
    ICommandHandler<TCommand> inner, IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    public async Task Handle(TCommand command, CancellationToken ct = default)
    {
        await validators.ValidateAsync(command, ct);
        await inner.Handle(command, ct);
    }
}

/// <inheritdoc cref="ValidationDecorator{TCommand}" />
internal sealed class ValidationDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner, IEnumerable<IValidator<TCommand>> validators)
    : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<TResult> Handle(TCommand command, CancellationToken ct = default)
    {
        await validators.ValidateAsync(command, ct);
        return await inner.Handle(command, ct);
    }
}

file static class Validation
{
    public static async Task ValidateAsync<TCommand>(
        this IEnumerable<IValidator<TCommand>> validators, TCommand command, CancellationToken ct)
    {
        foreach (var validator in validators)
        {
            await validator.ValidateAndThrowAsync(command, ct);
        }
    }
}
