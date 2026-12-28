namespace EmberTasks.Kiln.Ui;

/// <summary>Lets the pin that the player points at wiggle for a moment, as if it had been tapped.</summary>
/// <remarks>Only one pin can be pointed at, so all pins share one instance. Use it on one thread.</remarks>
internal sealed class PinWiggle
{
    /// <summary>How many steps the pin can turn to each side.</summary>
    public const int LargestStep = 3;

    /// <summary>How long a pin wiggles.</summary>
    public const long DurationMilliseconds = 500;

    private const float SwingMilliseconds = 170;

    private string? activeId;
    private long startedAt;

    /// <summary>Returns how far a pin is turned now, in steps to the left (negative) or right.</summary>
    /// <param name="id">The pin that is being drawn.</param>
    /// <param name="isActive">Whether the player points at it or selected it with a controller.</param>
    /// <param name="wasClicked">Whether it was clicked now, which makes it wiggle again.</param>
    /// <param name="tickCount">The current time in milliseconds.</param>
    public int GetStep(string id, bool isActive, bool wasClicked, long tickCount)
    {
        if (!isActive)
        {
            if (activeId == id)
            {
                activeId = null;
            }

            return 0;
        }

        if (activeId != id || wasClicked)
        {
            activeId = id;
            startedAt = tickCount;
        }

        var elapsed = tickCount - startedAt;

        if (elapsed >= DurationMilliseconds)
        {
            return 0;
        }

        // Every swing is smaller than the one before.
        var strength = 1 - (elapsed / (float)DurationMilliseconds);
        var swing = MathF.Sin(elapsed / SwingMilliseconds * MathF.Tau);
        return Math.Clamp((int)MathF.Round(swing * strength * (LargestStep + 0.9f)), -LargestStep, LargestStep);
    }
}
