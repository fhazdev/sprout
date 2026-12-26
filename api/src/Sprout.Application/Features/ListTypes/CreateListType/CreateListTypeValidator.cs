using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.ListTypes.CreateListType;

internal sealed class CreateListTypeValidator : AbstractValidator<CreateListTypeCommand>
{
    public CreateListTypeValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty().WithMessage("Give the type a name.")
            .MaximumLength(ListType.MaxNameLength);
        RuleFor(command => command.Blurb).MaximumLength(ListType.MaxBlurbLength);
    }
}
