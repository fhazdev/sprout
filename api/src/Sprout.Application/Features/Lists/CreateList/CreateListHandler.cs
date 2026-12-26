using Sprout.Application.Features.ListTypes;
using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Lists.CreateList;

internal sealed class CreateListHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<CreateListCommand, CreateListResponse>
{
    public async Task<CreateListResponse> Handle(CreateListCommand command, CancellationToken ct = default)
    {
        var type = await db.ListTypes.GetOwnedAsync(command.ListTypeId, currentUser, ct);

        var list = TodoList.Create(currentUser.Id, command.Name, type.Id);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync(ct);

        return new CreateListResponse(list.Id);
    }
}
