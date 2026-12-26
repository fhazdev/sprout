using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Items.EditItem;

internal sealed class EditItemValidator : AbstractValidator<EditItemCommand>
{
    public EditItemValidator() =>
        RuleFor(command => command.Text)
            .NotEmpty().WithMessage("An item needs some text.")
            .MaximumLength(TodoItem.MaxTextLength);
}
