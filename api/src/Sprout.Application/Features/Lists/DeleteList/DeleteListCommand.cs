namespace Sprout.Application.Features.Lists.DeleteList;

/// <summary>Deletes a list and everything on it.</summary>
public sealed record DeleteListCommand(Guid ListId) : ICommand;
