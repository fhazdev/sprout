using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.ListTypes.CreateListType;

internal sealed class CreateListTypeHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<CreateListTypeCommand, ListTypeResponse>
{
    public async Task<ListTypeResponse> Handle(CreateListTypeCommand command, CancellationToken ct = default)
    {
        var type = ListType.Create(currentUser.Id, command.Name, command.Blurb);
        await db.ListTypes.RequireUnusedNameAsync(type, ct);

        db.ListTypes.Add(type);
        await db.SaveChangesAsync(ct);

        return ListTypeResponse.From(type, listCount: 0);
    }
}
