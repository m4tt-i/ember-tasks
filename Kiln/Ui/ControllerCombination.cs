namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Recognizes that a combination of controller buttons was pressed and completely let go again.
/// </summary>
/// <remarks>
/// It reacts to the release: if the window closed while a button was still down, the game would receive that button.
/// The press that opened the window does not count, because every button must have been up once before.
/// </remarks>
internal sealed class ControllerCombination
{
    private bool isReady;
    private bool wasComplete;

    /// <summary>Processes one frame and returns true once for each completed press.</summary>
    /// <param name="areAllDown">Whether every button of the combination is down.</param>
    /// <param name="isAnyDown">Whether at least one of them is down.</param>
    public bool Update(bool areAllDown, bool isAnyDown)
    {
        if (isAnyDown)
        {
            wasComplete |= isReady && areAllDown;
            return false;
        }

        var isFinished = wasComplete;
        isReady = true;
        wasComplete = false;
        return isFinished;
    }

    /// <summary>Starts over, for example when the window closes.</summary>
    public void Reset()
    {
        isReady = false;
        wasComplete = false;
    }
}
