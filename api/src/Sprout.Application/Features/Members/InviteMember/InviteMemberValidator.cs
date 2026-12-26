using Sprout.Domain.Users;

namespace Sprout.Application.Features.Members.InviteMember;

internal sealed class InviteMemberValidator : AbstractValidator<InviteMemberCommand>
{
    public InviteMemberValidator() =>
        RuleFor(command => command.Email)
            .NotEmpty().WithMessage("Enter an email address.")
            .EmailAddress().WithMessage("That does not look like an email address.")
            .MaximumLength(EmailAddress.MaxLength);
}
