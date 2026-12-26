namespace Sprout.Application.Features.ListTypes.RenameCategory;

/// <summary>Renames a category. Returns all of the type's categories in order.</summary>
public sealed record RenameCategoryCommand(Guid ListTypeId, Guid CategoryId, string Name)
    : ICommand<IReadOnlyList<CategoryResponse>>;
