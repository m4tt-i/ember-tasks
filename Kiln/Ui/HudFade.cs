namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Fades the whole HUD out and in when the game hides and shows its own, for example around a teleport.
/// </summary>
/// <remarks>Call <see cref="Update"/> once per frame, on one thread.</remarks>
internal sealed class HudFade
{
    /// <summary>How long the HUD takes to disappear. Short, so that little of it is left on a black screen.</summary>
    public const long OutMilliseconds = 350;

    /// <summary>How long the HUD takes to appear.</summary>
    public const long InMilliseconds = 700;

    // The game stutters while it loads. One long frame must not skip the whole fade.
    private const long LongestStepMilliseconds = 50;

    private long? updatedAt;

    /// <summary>Gets how opaque the HUD is, from 0 to 1.</summary>
    public float Opacity { get; private set; }

    /// <summary>Moves the opacity towards its goal.</summary>
    /// <param name="isShown">Whether the HUD should be visible.</param>
    /// <param name="tickCount">The current time in milliseconds.</param>
    /// <param name="isEnabled">Whether the HUD fades. Otherwise it changes at once.</param>
    public void Update(bool isShown, long tickCount, bool isEnabled)
    {
        var elapsed = Math.Clamp(tickCount - (updatedAt ?? tickCount), 0, LongestStepMilliseconds);
        updatedAt = tickCount;

        if (!isEnabled)
        {
            Opacity = isShown ? 1 : 0;
            return;
        }

        var change = isShown ? elapsed / (float)InMilliseconds : -elapsed / (float)OutMilliseconds;
        Opacity = Math.Clamp(Opacity + change, 0, 1);
    }

    /// <summary>Hides the HUD at once, for example after a world was left.</summary>
    public void Reset()
    {
        updatedAt = null;
        Opacity = 0;
    }
}
