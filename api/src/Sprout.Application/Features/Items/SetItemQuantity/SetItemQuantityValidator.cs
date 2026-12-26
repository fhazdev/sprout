using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Items.SetItemQuantity;

internal sealed class SetItemQuantityValidator : AbstractValidator<SetItemQuantityCommand>
{
    public SetItemQuantityValidator() =>
        RuleFor(command => command.Quantity).InclusiveBetween(TodoItem.MinQuantity, TodoItem.MaxQuantity);
}
