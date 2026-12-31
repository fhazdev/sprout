namespace Sprout.Application.Features.Browser.RecordPageLoad;

internal sealed class RecordPageLoadValidator : AbstractValidator<RecordPageLoadCommand>
{
    private const int TenMinutes = 600_000;

    /// <summary>Anyone can send this, and one absurd time would spoil the longest one in the report.</summary>
    public RecordPageLoadValidator() =>
        RuleFor(command => command.Ms).GreaterThan(0).LessThanOrEqualTo(TenMinutes);
}
