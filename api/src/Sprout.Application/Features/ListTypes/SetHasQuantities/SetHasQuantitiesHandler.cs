namespace Sprout.Application.Features.ListTypes.SetHasQuantities;

internal sealed class SetHasQuantitiesHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<SetHasQuantitiesCommand>
{
    public async Task Handle(SetHasQuantitiesCommand command, CancellationToken ct = default)
    {
        var type = await db.ListTypes.GetOwnedAsync(command.ListTypeId, currentUser, ct);

        type.SetHasQuantities(command.HasQuantities);
        await db.SaveChangesAsync(ct);
    }
}
