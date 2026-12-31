namespace Sprout.Application.Features.ListTypes.GetListTypes;

internal sealed class GetListTypesHandler(IAppDbContext db, ICurrentUser currentUser)
    : IQueryHandler<GetListTypesQuery, IReadOnlyList<ListTypeResponse>>
{
    public async Task<IReadOnlyList<ListTypeResponse>> Handle(GetListTypesQuery query, CancellationToken ct = default)
    {
        var types = await db.ListTypes
            .TagWith("Types")
            .AsNoTracking()
            .Include(type => type.Categories)
            .Where(type => type.OwnerId == currentUser.Id)
            .OrderByDescending(type => type.IsDefault)
            .ThenBy(type => type.CreatedAt)
            .ThenBy(type => type.Name) // The starter types are created together.
            .Select(type => new { Type = type, ListCount = db.TodoLists.Count(list => list.ListTypeId == type.Id) })
            .ToListAsync(ct);

        return [.. types.Select(row => ListTypeResponse.From(row.Type, row.ListCount))];
    }
}
