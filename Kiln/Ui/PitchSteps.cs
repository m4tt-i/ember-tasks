namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Turns an upward or downward turn of the camera into steps through the entries of the HUD.
/// </summary>
/// <remarks>
/// Kiln does not report the movement of the mouse while no pointer is shown. The camera follows the mouse, though, and
/// Kiln reports where it looks.
/// </remarks>
internal sealed class PitchSteps
{
    private float? start;

    /// <summary>Forgets where the camera looked, so that the next angle counts as the beginning.</summary>
    public void Reset() => start = null;

    /// <summary>Returns the steps since the last one, down as a positive number.</summary>
    /// <param name="pitch">The angle of the camera above the horizon in degrees.</param>
    /// <param name="degreesPerStep">How far the camera turns for one entry.</param>
    public int Take(float pitch, float degreesPerStep)
    {
        if (!float.IsFinite(pitch))
        {
            return 0;
        }

        var steps = (int)(((start ??= pitch) - pitch) / degreesPerStep);

        // Going back takes a whole step again. Otherwise, a shaking camera could jump between two entries.
        if (steps != 0)
        {
            start = pitch;
        }

        return steps;
    }
}
