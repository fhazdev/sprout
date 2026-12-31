namespace Sprout.Application.Features.Browser.RecordPageLoad;

public sealed record RecordPageLoadCommand(double Ms) : ICommand;
