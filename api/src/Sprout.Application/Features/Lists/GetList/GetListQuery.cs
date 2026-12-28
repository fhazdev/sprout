using Sprout.Application.Features.Items;
using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.Members;
using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Lists.GetList;

/// <summary>Everything the list screen shows.</summary>
public sealed record GetListQuery(Guid ListId) : IQuery<ListResponse>;

/// <param name="Categories">In the type's order.</param>
/// <param name="HasQuantities">Whether to show the quantity of each item.</param>
/// <param name="IsPlain">True when no item has a category, so the list shows no category headings.</param>
/// <param name="Items">Open items in the caller's chosen order, then completed ones, newest first.</param>
public sealed record ListResponse(
    Guid Id,
    string Name,
    Guid ListTypeId,
    string TypeName,
    IReadOnlyList<CategoryResponse> Categories,
    bool HasQuantities,
    SortMode Sort,
    bool ShowCompleted,
    bool IsPlain,
    ListRole MyRole,
    IReadOnlyList<ItemResponse> Items,
    IReadOnlyList<MemberResponse> Members);
