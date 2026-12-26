namespace Sprout.Application.Features.ListTypes.RenameListType;

public sealed record RenameListTypeCommand(Guid ListTypeId, string Name) : ICommand;
