namespace Sprout.Application.Features.ListTypes.MoveCategory;

/// <summary>
/// Moves a category one place, which re-groups every list of the type. Returns all of its categories in order.
/// </summary>
public sealed record MoveCategoryCommand(Guid ListTypeId, Guid CategoryId, MoveDirection Direction)
    : ICommand<IReadOnlyList<CategoryResponse>>;

public enum MoveDirection
{
    Up,
    Down,
}
