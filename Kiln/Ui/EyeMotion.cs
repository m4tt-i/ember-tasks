namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Moves an eye symbol a little when the player points at it: an open one grows and opens wide, a closed one
/// peeks. Use it on one thread and call <see cref="Update"/> once per drawn frame.
/// </summary>
internal sealed class EyeMotion
{
    /// <summary>How far an eye opens that is closed and pointed at.</summary>
    public const float Peeking = 0.5f;

    /// <summary>How far an eye opens that is open and pointed at.</summary>
    public const float Surprised = 1.25f;

    /// <summary>How much larger an open eye is drawn while it is pointed at.</summary>
    public const float LargestSize = 1.5f;

    // The time from fully closed to fully open.
    private const float MovementMilliseconds = 90;

    private long updatedAt = long.MinValue;
    private bool wasOpen;

    // A click changes the eye. Until the pointer leaves it, the new state must be recognisable.
    private bool isHoverIgnored;

    /// <summary>Gets how far the eye is open: 0 is closed, 1 is open.</summary>
    public float Openness { get; private set; }

    /// <summary>Gets how large the eye is drawn: 1 is its usual size.</summary>
    public float Size { get; private set; } = 1;

    /// <summary>Moves the lid.</summary>
    /// <param name="isOpen">Whether the eye is open when nobody points at it.</param>
    /// <param name="isHovered">Whether the player points at it or selected it with a controller.</param>
    /// <param name="tickCount">The current time in milliseconds.</param>
    public void Update(bool isOpen, bool isHovered, long tickCount)
    {
        var isFirst = updatedAt == long.MinValue;

        if (!isHovered)
        {
            isHoverIgnored = false;
        }
        else
        {
            isHoverIgnored |= !isFirst && isOpen != wasOpen;
        }

        var reacts = isHovered && !isHoverIgnored;
        var target = isOpen ? (reacts ? Surprised : 1) : (reacts ? Peeking : 0);
        var targetSize = isOpen && reacts ? LargestSize : 1;
        var step = isFirst ? float.MaxValue : MathF.Max(0, tickCount - updatedAt) / MovementMilliseconds;
        Openness += Math.Clamp(target - Openness, -step, step);
        Size += Math.Clamp(targetSize - Size, -step, step);
        updatedAt = tickCount;
        wasOpen = isOpen;
    }
}
