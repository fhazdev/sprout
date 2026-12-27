using Sprout.Domain.ListTypes;

namespace Sprout.Application.Features.ListTypes;

internal static class ListTypeAccess
{
    /// <exception cref="NotFoundException">There is no such type, or it belongs to someone else.</exception>
    public static async Task<ListType> GetOwnedAsync(
        this IQueryable<ListType> types, Guid listTypeId, ICurrentUser currentUser, CancellationToken ct) =>
        await types
            .TagWith("Type")
            .SingleOrDefaultAsync(type => type.Id == listTypeId && type.OwnerId == currentUser.Id, ct)
        ?? throw new NotFoundException("That list type");

    /// <summary>Loads a type with its categories, and checks that the category is one of them.</summary>
    public static async Task<ListType> GetTypeWithCategoryAsync(
        this IAppDbContext db, Guid listTypeId, Guid categoryId, ICurrentUser currentUser, CancellationToken ct)
    {
        var type = await db.ListTypes
            .Include(type => type.Categories)
            .GetOwnedAsync(listTypeId, currentUser, ct);

        return type.FindCategory(categoryId) is null ? throw new NotFoundException("That category") : type;
    }

    /// <summary>Checks a new or renamed type before it is saved. The database ignores capitals in these names.</summary>
    public static async Task RequireUnusedNameAsync(
        this IQueryable<ListType> types, ListType type, CancellationToken ct)
    {
        if (await types.TagWith("SameName").AnyAsync(
            other => other.OwnerId == type.OwnerId && other.Name == type.Name && other.Id != type.Id, ct))
        {
            throw new ConflictException($"You already have a list type called \"{type.Name}\".");
        }
    }
}
