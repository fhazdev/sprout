using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Items.AddItem;

internal sealed class AddItemValidator : AbstractValidator<AddItemCommand>
{
    public AddItemValidator() =>
        RuleFor(command => command.Text)
            .NotEmpty().WithMessage("Type what needs doing.")
            .MaximumLength(TodoItem.MaxTextLength);
}
