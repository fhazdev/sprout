using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.ListTypes.RenameListType;

internal sealed class RenameListTypeValidator : AbstractValidator<RenameListTypeCommand>
{
    public RenameListTypeValidator() =>
        RuleFor(command => command.Name)
            .NotEmpty().WithMessage("Give the type a name.")
            .MaximumLength(ListType.MaxNameLength);
}
