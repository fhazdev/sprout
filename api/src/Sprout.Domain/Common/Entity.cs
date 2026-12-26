namespace Sprout.Domain.Common;

/// <summary>Base for everything stored. Ids are created here, so related entities can be linked before saving.</summary>
public abstract class Entity
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;

    public void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
