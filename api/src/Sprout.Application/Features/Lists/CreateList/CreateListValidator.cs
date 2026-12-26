using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Lists.CreateList;

internal sealed class CreateListValidator : AbstractValidator<CreateListCommand>
{
    public CreateListValidator()
    {
        RuleFor(command => command.Name).MaximumLength(TodoList.MaxNameLength);
        RuleFor(command => command.ListTypeId).NotEmpty().WithMessage("Choose a list type.");
    }
}
