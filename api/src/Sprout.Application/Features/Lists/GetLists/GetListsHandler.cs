using Sprout.Application.Features.Members;
using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.Lists.GetLists;

internal sealed class GetListsHandler(IAppDbContext db, ICurrentUser currentUser)
    : IQueryHandler<GetListsQuery, IReadOnlyList<ListSummaryResponse>>
{
    public async Task<IReadOnlyList<ListSummaryResponse>> Handle(GetListsQuery query, CancellationToken ct = default)
    {
        var lists = await db.TodoLists
            .TagWith("Lists")
            .VisibleTo(currentUser.Id)
            .OrderByDescending(list => list.UpdatedAt)
            .ThenBy(list => list.Name) // Sample lists are created together.
            .Select(list => new
            {
                list.Id,
                list.Name,
                list.ListTypeId,
                TypeName = list.ListType!.Name,
                PaletteIndex = list.ListType.Categories
                    .OrderBy(category => category.Position)
                    .Select(category => category.PaletteIndex)
                    .FirstOrDefault(),
                OpenCount = list.Items.Count(item => !item.IsCompleted),
            })
            .ToListAsync(ct);

        var listIds = lists.Select(list => list.Id).ToList();
        var members = (await db.ListMembers
                .Where(member => listIds.Contains(member.TodoListId))
                .ToRows(db.Users)
                .TagWith("Members")
                .ToListAsync(ct))
            .ToLookup(member => member.TodoListId, member => MemberResponse.From(member, currentUser.Id));

        return
        [
            .. lists.Select(list =>
            {
                var swatch = CategoryPalette.Swatches[list.PaletteIndex];
                return new ListSummaryResponse(
                    list.Id,
                    list.Name,
                    list.ListTypeId,
                    list.TypeName,
                    swatch.Color,
                    swatch.Tint,
                    swatch.Deep,
                    list.OpenCount,
                    [.. members[list.Id]]);
            }),
        ];
    }
}
