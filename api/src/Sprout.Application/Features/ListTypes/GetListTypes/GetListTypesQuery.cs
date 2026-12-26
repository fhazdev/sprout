namespace Sprout.Application.Features.ListTypes.GetListTypes;

/// <summary>The caller's list types, with the default one first.</summary>
public sealed record GetListTypesQuery : IQuery<IReadOnlyList<ListTypeResponse>>;
