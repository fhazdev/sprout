namespace Sprout.Application.Features.ListTypes.CreateListType;

/// <summary>Creates a type with no categories, so its lists start as plain checklists.</summary>
public sealed record CreateListTypeCommand(string Name, string? Blurb) : ICommand<ListTypeResponse>;
