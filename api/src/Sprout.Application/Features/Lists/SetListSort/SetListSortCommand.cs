using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Lists.SetListSort;

/// <summary>Saves how the caller sorts this list. It does not change what other members see.</summary>
public sealed record SetListSortCommand(Guid ListId, SortMode Sort) : ICommand;
