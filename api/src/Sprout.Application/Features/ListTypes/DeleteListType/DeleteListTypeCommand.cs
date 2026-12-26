namespace Sprout.Application.Features.ListTypes.DeleteListType;

/// <summary>Deletes a type that no list uses.</summary>
public sealed record DeleteListTypeCommand(Guid ListTypeId) : ICommand;
