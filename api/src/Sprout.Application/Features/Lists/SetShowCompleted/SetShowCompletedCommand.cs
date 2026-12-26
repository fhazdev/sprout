namespace Sprout.Application.Features.Lists.SetShowCompleted;

/// <summary>Saves whether the caller has this list's completed section open.</summary>
public sealed record SetShowCompletedCommand(Guid ListId, bool ShowCompleted) : ICommand;
