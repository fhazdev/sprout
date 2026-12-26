namespace Sprout.Application.Features.ListTypes.AddCategory;

/// <summary>Adds a category at the end. Returns all of the type's categories in order.</summary>
public sealed record AddCategoryCommand(Guid ListTypeId, string Name) : ICommand<IReadOnlyList<CategoryResponse>>;
