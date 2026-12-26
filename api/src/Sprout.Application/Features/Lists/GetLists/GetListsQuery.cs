using Sprout.Application.Features.Members;

namespace Sprout.Application.Features.Lists.GetLists;

/// <summary>Every list the caller is on, most recently changed first.</summary>
public sealed record GetListsQuery : IQuery<IReadOnlyList<ListSummaryResponse>>;

/// <param name="TypeColor">The colours of the type's first category, for the list's icon.</param>
public sealed record ListSummaryResponse(
    Guid Id,
    string Name,
    Guid ListTypeId,
    string TypeName,
    string TypeColor,
    string TypeTint,
    string TypeDeep,
    int OpenCount,
    IReadOnlyList<MemberResponse> Members);
