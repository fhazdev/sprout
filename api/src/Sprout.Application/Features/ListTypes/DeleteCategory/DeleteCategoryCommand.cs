namespace Sprout.Application.Features.ListTypes.DeleteCategory;

/// <summary>
/// Deletes a category. Items that used it stay on their lists without one. Returns the remaining categories in order.
/// </summary>
public sealed record DeleteCategoryCommand(Guid ListTypeId, Guid CategoryId)
    : ICommand<IReadOnlyList<CategoryResponse>>;
