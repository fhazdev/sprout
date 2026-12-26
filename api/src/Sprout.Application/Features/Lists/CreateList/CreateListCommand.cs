namespace Sprout.Application.Features.Lists.CreateList;

/// <summary>Creates an empty list. Without a name it is called "Untitled list".</summary>
public sealed record CreateListCommand(string? Name, Guid ListTypeId) : ICommand<CreateListResponse>;

public sealed record CreateListResponse(Guid Id);
