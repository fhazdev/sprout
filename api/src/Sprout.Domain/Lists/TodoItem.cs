using Sprout.Domain.Common;

namespace Sprout.Domain.Lists;

/// <summary>One item on a list.</summary>
public sealed class TodoItem : Entity
{
    public const int MaxTextLength = 500;
    public const int MinQuantity = 1;
    public const int MaxQuantity = 999;

    private TodoItem() { }

    internal TodoItem(Guid todoListId, string text, Guid? categoryId, DateOnly? dueOn, int position, Guid createdBy)
    {
        TodoListId = todoListId;
        Text = NormaliseText(text);
        CategoryId = categoryId;
        DueOn = dueOn;
        Position = position;
        CreatedBy = createdBy;
    }

    public Guid TodoListId { get; private set; }

    public string Text { get; private set; } = string.Empty;

    /// <summary>A category of the list's type, or null if the item has none.</summary>
    public Guid? CategoryId { get; private set; }

    public DateOnly? DueOn { get; private set; }

    public int Quantity { get; private set; } = MinQuantity;

    public bool IsCompleted { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Null if the item is open, or that person deleted their account.</summary>
    public Guid? CompletedBy { get; private set; }

    /// <summary>The order items were added, from zero.</summary>
    public int Position { get; private set; }

    /// <summary>Null if that person deleted their account.</summary>
    public Guid? CreatedBy { get; private set; }

    /// <summary>Ticks or unticks the item. Does nothing if it already is, so the first person to tick it is kept.</summary>
    public void SetCompleted(bool completed, Guid userId, DateTimeOffset now)
    {
        if (IsCompleted == completed)
        {
            return;
        }

        IsCompleted = completed;
        CompletedAt = completed ? now : null;
        CompletedBy = completed ? userId : null;
        Touch();
    }

    public void Edit(string text, Guid? categoryId, DateOnly? dueOn)
    {
        Text = NormaliseText(text);
        CategoryId = categoryId;
        DueOn = dueOn;
        Touch();
    }

    public void ClearCategory()
    {
        CategoryId = null;
        Touch();
    }

    public void SetQuantity(int quantity)
    {
        if (quantity is < MinQuantity or > MaxQuantity)
        {
            throw new DomainException($"A quantity must be between {MinQuantity} and {MaxQuantity}.");
        }

        Quantity = quantity;
        Touch();
    }

    private static string NormaliseText(string? text) => RequiredText.Normalise(text, "An item", MaxTextLength);
}
