namespace EmberTasks.Kiln.Ui;

/// <summary>Describes what a player did with a button that has a short and a long action.</summary>
internal enum TapOrHoldResult
{
    /// <summary>Nothing was decided in this frame.</summary>
    None,

    /// <summary>The button was released early.</summary>
    Tap,

    /// <summary>The button has been held long enough. Reported once per press.</summary>
    Hold
}

/// <summary>Distinguishes a short press from holding one button.</summary>
internal sealed class TapOrHold
{
    /// <summary>The time after which a press counts as holding.</summary>
    public const long HoldMilliseconds = 600;

    private long? pressedAt;

    /// <summary>Processes one frame.</summary>
    /// <param name="wasPressed">Whether the button went down in this frame.</param>
    /// <param name="isDown">Whether the button is down now.</param>
    /// <param name="tickCount">The current time in milliseconds.</param>
    public TapOrHoldResult Update(bool wasPressed, bool isDown, long tickCount)
    {
        if (wasPressed)
        {
            pressedAt = tickCount;
        }

        if (pressedAt is not { } start)
        {
            return TapOrHoldResult.None;
        }

        // Checked before the release, so a slow frame cannot turn a long press into a short one.
        if (tickCount - start >= HoldMilliseconds)
        {
            pressedAt = null;
            return TapOrHoldResult.Hold;
        }

        if (isDown)
        {
            return TapOrHoldResult.None;
        }

        pressedAt = null;
        return TapOrHoldResult.Tap;
    }

    /// <summary>Forgets a press that has not been decided yet.</summary>
    public void Reset() => pressedAt = null;
}
