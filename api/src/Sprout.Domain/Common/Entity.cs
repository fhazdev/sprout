namespace Sprout.Domain.Common;

/// <summary>Base for everything stored, except telemetry's totals. Ids are created here, so related entities can be linked before saving.</summary>
public abstract class Entity
{
    private bool _isTouched;

    public Guid Id { get; private set; } = Guid.CreateVersion7();

    /// <summary>Filled in when it is first saved.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Marks this as changed. <see cref="UpdatedAt" /> moves on when it is saved.</summary>
    public void Touch() => _isTouched = true;

    /// <summary>Called when this is about to be saved, because entities have no clock.</summary>
    public void SetTimes(DateTimeOffset now, bool isNew)
    {
        if (isNew)
        {
            CreatedAt = now;
        }

        if (isNew || _isTouched)
        {
            UpdatedAt = now;
        }

        _isTouched = false;
    }
}
