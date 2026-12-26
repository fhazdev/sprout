namespace Sprout.Application.Features.ListTypes.MoveCategory;

internal sealed class MoveCategoryHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<MoveCategoryCommand, IReadOnlyList<CategoryResponse>>
{
    public async Task<IReadOnlyList<CategoryResponse>> Handle(MoveCategoryCommand command, CancellationToken ct = default)
    {
        var type = await db.GetTypeWithCategoryAsync(command.ListTypeId, command.CategoryId, currentUser, ct);

        if (command.Direction == MoveDirection.Up)
        {
            type.MoveCategoryUp(command.CategoryId);
        }
        else
        {
            type.MoveCategoryDown(command.CategoryId);
        }

        await db.SaveChangesAsync(ct);

        return CategoryResponse.FromType(type);
    }
}
