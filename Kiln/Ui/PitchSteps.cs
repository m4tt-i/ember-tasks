namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Turns an upward or downward turn of the camera into steps through the entries of the HUD.
/// </summary>
/// <remarks>
/// Kiln does not report the movement of the mouse while no pointer is shown. The camera follows the mouse, though, and
/// Kiln reports where it looks. The selection rests on every entry for a moment, so that a quick movement skips none.
/// </remarks>
internal sealed class PitchSteps
{
    /// <summary>How long the selection stays on an entry at least. Movement during this time does not count.</summary>
    public const long RestMilliseconds = 110;

    private float? start;
    private long restsUntil;

    /// <summary>Forgets where the camera looked, so that the next angle counts as the beginning.</summary>
    public void Reset()
    {
        start = null;
        restsUntil = 0;
    }

    /// <summary>Returns 1 for a step down, -1 for a step up, or 0.</summary>
    /// <param name="pitch">The angle of the camera above the horizon in degrees.</param>
    /// <param name="degreesPerStep">How far the camera turns for one entry.</param>
    /// <param name="tickCount">The current time in milliseconds.</param>
    public int Take(float pitch, float degreesPerStep, long tickCount)
    {
        if (!float.IsFinite(pitch))
        {
            return 0;
        }

        if (start is null || tickCount < restsUntil)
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
        restsUntil = tickCount + RestMilliseconds;
        return MathF.Sign(turn);
    }
}
