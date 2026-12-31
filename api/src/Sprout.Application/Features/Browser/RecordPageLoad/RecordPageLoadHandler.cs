using Microsoft.Extensions.Logging;

namespace Sprout.Application.Features.Browser.RecordPageLoad;

internal sealed class RecordPageLoadHandler(ILogger<RecordPageLoadHandler> logger) : ICommandHandler<RecordPageLoadCommand>
{
    public Task Handle(RecordPageLoadCommand command, CancellationToken ct = default)
    {
        logger.LogInformation("A page loaded in {PageLoadMs} ms", Math.Round(command.Ms));
        return Task.CompletedTask;
    }
}
