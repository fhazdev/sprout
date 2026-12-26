namespace Sprout.Application.Features.ListTypes.RenameCategory;

internal sealed class RenameCategoryHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<RenameCategoryCommand, IReadOnlyList<CategoryResponse>>
{
    public async Task<IReadOnlyList<CategoryResponse>> Handle(
        RenameCategoryCommand command, CancellationToken ct = default)
    {
        var type = await db.GetTypeWithCategoryAsync(command.ListTypeId, command.CategoryId, currentUser, ct);

        type.RenameCategory(command.CategoryId, command.Name);
        await db.SaveChangesAsync(ct);

        return CategoryResponse.FromType(type);
    }
}
