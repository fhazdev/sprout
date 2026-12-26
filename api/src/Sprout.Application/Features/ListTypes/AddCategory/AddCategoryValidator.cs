using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.ListTypes.AddCategory;

internal sealed class AddCategoryValidator : AbstractValidator<AddCategoryCommand>
{
    public AddCategoryValidator() =>
        RuleFor(command => command.Name)
            .NotEmpty().WithMessage("Give the category a name.")
            .MaximumLength(Category.MaxNameLength);
}
