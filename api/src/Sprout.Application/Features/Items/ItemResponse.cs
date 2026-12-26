using Sprout.Domain.Lists;

namespace Sprout.Application.Features.Items;

public sealed record ItemResponse(
    Guid Id, string Text, Guid? CategoryId, DateOnly? DueOn, int Quantity, bool IsCompleted, int Position)
{
    internal static ItemResponse From(TodoItem item) => new(
        item.Id, item.Text, item.CategoryId, item.DueOn, item.Quantity, item.IsCompleted, item.Position);
}
