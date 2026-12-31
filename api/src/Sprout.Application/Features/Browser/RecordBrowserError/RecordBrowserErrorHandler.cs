using Microsoft.Extensions.Logging;

namespace Sprout.Application.Features.Browser.RecordBrowserError;

internal sealed class RecordBrowserErrorHandler(ILogger<RecordBrowserErrorHandler> logger)
    : ICommandHandler<RecordBrowserErrorCommand>
{
    /// <summary>Anyone can send any type, and each one would be a new total, so the rest are counted together.</summary>
    private static readonly string[] _knownTypes =
        ["Error", "TypeError", "ReferenceError", "RangeError", "SyntaxError", "DOMException"];

    public Task Handle(RecordBrowserErrorCommand command, CancellationToken ct = default)
    {
        var type = _knownTypes.Contains(command.Type) ? command.Type : "Other";
        logger.LogWarning("{BrowserError} in a browser at {Place}", type, command.Place);
        return Task.CompletedTask;
    }
}
