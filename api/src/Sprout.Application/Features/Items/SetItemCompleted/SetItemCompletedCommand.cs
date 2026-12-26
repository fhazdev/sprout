namespace Sprout.Application.Features.Items.SetItemCompleted;

/// <summary>
/// Ticks or unticks an item. It says which, rather than "toggle", so that two people ticking the same item, or one
/// request sent twice, cannot undo each other.
/// </summary>
public sealed record SetItemCompletedCommand(Guid ListId, Guid ItemId, bool IsCompleted) : ICommand<ItemResponse>;
