using System.Text.RegularExpressions;

namespace Sprout.Application.Features.Browser.RecordBrowserError;

internal sealed partial class RecordBrowserErrorValidator : AbstractValidator<RecordBrowserErrorCommand>
{
    public RecordBrowserErrorValidator()
    {
        RuleFor(command => command.Type).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Place).Matches(FilePosition());
    }

    /// <summary>A file name, line and column. Nothing else fits, so nobody's text can end up in the logs.</summary>
    [GeneratedRegex(@"^[A-Za-z0-9_-]{1,80}\.js:[0-9]{1,7}:[0-9]{1,7}\z")]
    private static partial Regex FilePosition();
}
