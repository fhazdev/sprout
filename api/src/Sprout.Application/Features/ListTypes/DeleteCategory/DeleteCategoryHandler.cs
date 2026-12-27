namespace Sprout.Application.Features.ListTypes.DeleteCategory;

internal sealed class DeleteCategoryHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<DeleteCategoryCommand, IReadOnlyList<CategoryResponse>>
{
    public async Task<IReadOnlyList<CategoryResponse>> Handle(
        DeleteCategoryCommand command, CancellationToken ct = default)
    {
        var type = await db.GetTypeWithCategoryAsync(command.ListTypeId, command.CategoryId, currentUser, ct);
        var items = await db.TodoItems
            .TagWith("Items")
            .Where(item => item.CategoryId == command.CategoryId)
            .ToListAsync(ct);

        foreach (var item in items)
        {
            item.ClearCategory();
        }

        type.RemoveCategory(command.CategoryId);
        await db.SaveChangesAsync(ct);

        return CategoryResponse.FromType(type);
    }
}
