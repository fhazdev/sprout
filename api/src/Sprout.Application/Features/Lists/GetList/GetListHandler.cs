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
            .GetVisibleAsync(query.ListId, currentUser, ct);
        var items = await db.TodoItems
            .TagWith("Items")
            .AsNoTracking()
            .Where(item => item.TodoListId == list.Id)
            .ToListAsync(ct);
        var members = await db.ListMembers
            .Where(member => member.TodoListId == list.Id)
            .ToRows(db.Users)
            .TagWith("Members")
            .ToListAsync(ct);

        var type = list.ListType!;
        var me = members.Find(member => member.UserId == currentUser.Id)
            // Removed from the list since the first query.
            ?? throw new NotFoundException("That list");
        var open = ItemOrdering.Sort(items.Where(item => !item.IsCompleted), type, me.Sort);
        var completed = items.Where(item => item.IsCompleted).OrderByDescending(item => item.CompletedAt);

        return new ListResponse(
            list.Id,
            list.Name,
            type.Id,
            type.Name,
            CategoryResponse.FromType(type),
            type.HasQuantities,
            me.Sort,
            me.ShowCompleted,
            ItemOrdering.IsPlain(items, type),
            me.Role,
            [.. open.Concat(completed).Select(ItemResponse.From)],
            [.. members.Select(member => MemberResponse.From(member, currentUser.Id))]);
    }
}
