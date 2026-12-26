using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Lists.RenameList;

internal sealed class RenameListValidator : AbstractValidator<RenameListCommand>
{
    public RenameListValidator() =>
        RuleFor(command => command.Name)
            .NotEmpty().WithMessage("Give the list a name.")
            .MaximumLength(TodoList.MaxNameLength);
}
