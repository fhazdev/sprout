using Sprout.Application.Features.Items;
using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.Members;
using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Lists.GetList;

internal sealed class GetListHandler(IAppDbContext db, ICurrentUser currentUser)
    : IQueryHandler<GetListQuery, ListResponse>
{
    public async Task<ListResponse> Handle(GetListQuery query, CancellationToken ct = default)
    {
        // Items and members are separate queries, because joining them all would repeat every item for every member.
        var list = await db.TodoLists
            .AsNoTracking()
            .Include(list => list.ListType!.Categories)
            .Include(list => list.Members.Where(member => member.UserId == currentUser.Id))
            .GetVisibleAsync(query.ListId, currentUser, ct);
        var items = await db.TodoItems
            .AsNoTracking()
            .Where(item => item.TodoListId == list.Id)
            .ToListAsync(ct);
        var members = await db.ListMembers
            .Where(member => member.TodoListId == list.Id)
            .ToRows(db.Users)
            .ToListAsync(ct);

        var type = list.ListType!;
        var me = list.Members[0];
        var open = ItemOrdering.Sort(items.Where(item => !item.IsCompleted), type, me.Sort);
        var completed = items.Where(item => item.IsCompleted).OrderByDescending(item => item.CompletedAt);

        return new ListResponse(
            list.Id,
            list.Name,
            type.Id,
            type.Name,
            CategoryResponse.FromType(type),
            me.Sort,
            me.ShowCompleted,
            ItemOrdering.IsPlain(items, type),
            me.Role,
            [.. open.Concat(completed).Select(ItemResponse.From)],
            [.. members.Select(member => MemberResponse.From(member, currentUser.Id))]);
    }
}
