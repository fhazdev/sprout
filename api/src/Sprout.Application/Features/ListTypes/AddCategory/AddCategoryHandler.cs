namespace Sprout.Application.Features.ListTypes.AddCategory;

internal sealed class AddCategoryHandler(IAppDbContext db, ICurrentUser currentUser)
    : ICommandHandler<AddCategoryCommand, IReadOnlyList<CategoryResponse>>
{
    public async Task<IReadOnlyList<CategoryResponse>> Handle(AddCategoryCommand command, CancellationToken ct = default)
    {
        var type = await db.ListTypes
            .Include(type => type.Categories)
            .GetOwnedAsync(command.ListTypeId, currentUser, ct);

        type.AddCategory(command.Name);
        await db.SaveChangesAsync(ct);

        return CategoryResponse.FromType(type);
    }
}
