namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Turns an upward or downward turn of the camera into steps through the entries of the HUD.
/// </summary>
/// <remarks>
/// Kiln does not report the movement of the mouse while no pointer is shown. The camera follows the mouse, though, and
/// Kiln reports where it looks. A quick movement passes the entries one after the other instead of jumping over some. The
/// camera itself never stops for that, because stopping it felt jerky in the game.
/// </remarks>
internal sealed class PitchSteps
{
    /// <summary>The shortest time between two steps, so that every entry on the way can be seen.</summary>
    public const long StepMilliseconds = 45;

    // A quick movement may be this far ahead. More would let the selection run on after the mouse has stopped.
    private const int MaximumStepsAhead = 2;

    private float? start;
    private long nextStepAt;

    /// <summary>Forgets where the camera looked, so that the next angle counts as the beginning.</summary>
    public void Reset()
    {
        start = null;
        nextStepAt = 0;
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

        var limit = MaximumStepsAhead * degreesPerStep;
        var turn = Math.Clamp((start ?? pitch) - pitch, -limit, limit);
        start = pitch + turn;

        if (MathF.Abs(turn) < degreesPerStep || tickCount < nextStepAt)
        {
            return 0;
        }

        // Going back takes a whole step again. Otherwise, a shaking camera could jump between two entries.
        var step = MathF.Sign(turn);
        start -= step * degreesPerStep;
        nextStepAt = tickCount + StepMilliseconds;
        return step;
    }
}
