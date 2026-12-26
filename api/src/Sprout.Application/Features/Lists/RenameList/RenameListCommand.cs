namespace Sprout.Application.Features.Lists.RenameList;

public sealed record RenameListCommand(Guid ListId, string Name) : ICommand;
