namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Turns an upward or downward turn of the camera into steps through the entries of the HUD.
/// </summary>
/// <remarks>
/// Kiln does not report the movement of the mouse while no pointer is shown. The camera follows the mouse, though, and
/// Kiln reports where it looks. The selection can rest on every entry for a moment, so that a quick movement skips none.
/// The camera must stand still meanwhile: whatever it turns during the rest is lost, and its range is limited.
/// </remarks>
internal sealed class PitchSteps
{
    private float? start;
    private long restsUntil;

    /// <summary>Forgets where the camera looked, so that the next angle counts as the beginning.</summary>
    public void Reset()
    {
        start = null;
        restsUntil = 0;
    }

    /// <summary>Returns whether the selection rests on an entry, so that the camera should stand still.</summary>
    public bool IsResting(long tickCount) => tickCount < restsUntil;

    /// <summary>Returns 1 for a step down, -1 for a step up, or 0.</summary>
    /// <param name="pitch">The angle of the camera above the horizon in degrees.</param>
    /// <param name="degreesPerStep">How far the camera turns for one entry.</param>
    /// <param name="tickCount">The current time in milliseconds.</param>
    /// <param name="restMilliseconds">How long the selection stays on the next entry at least, or 0 if the camera cannot be held.</param>
    public int Take(float pitch, float degreesPerStep, long tickCount, long restMilliseconds)
    {
        if (!float.IsFinite(pitch))
        {
            return 0;
        }

        if (start is null || IsResting(tickCount))
        {
            start = pitch;
            return 0;
        }

        var turn = start.Value - pitch;

        if (MathF.Abs(turn) < degreesPerStep)
        {
            return 0;
        }

        // Going back takes a whole step again. Otherwise, a shaking camera could jump between two entries.
        start = pitch;
        restsUntil = tickCount + restMilliseconds;
        return MathF.Sign(turn);
    }
}
