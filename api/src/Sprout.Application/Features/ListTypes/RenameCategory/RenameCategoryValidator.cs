using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.ListTypes.RenameCategory;

internal sealed class RenameCategoryValidator : AbstractValidator<RenameCategoryCommand>
{
    public RenameCategoryValidator() =>
        RuleFor(command => command.Name)
            .NotEmpty().WithMessage("Give the category a name.")
            .MaximumLength(Category.MaxNameLength);
}
