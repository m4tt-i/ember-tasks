namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Asks for a second click before many tasks are deleted at once, because that cannot be undone.
/// </summary>
/// <remarks>Without any time in between, a double-click would answer its own question.</remarks>
internal sealed class RemovalConfirmation
{
    /// <summary>How long after the first click a second one is still ignored.</summary>
    public const long GuardMilliseconds = 500;

    /// <summary>How long after the first click the question stays.</summary>
    public const long TimeoutMilliseconds = 5000;

    private int askedCount;
    private long askedAt;

    /// <summary>Reports whether the next click deletes. A changed number of tasks takes the question back.</summary>
    public bool IsAsking(int count, long tickCount) =>
        askedCount > 0 && askedCount == count && tickCount - askedAt <= TimeoutMilliseconds;

    /// <summary>Takes a click and returns whether the tasks may be deleted now.</summary>
    public bool Click(int count, long tickCount)
    {
        if (!IsAsking(count, tickCount))
        {
            askedCount = count;
            askedAt = tickCount;
            return false;
        }

        if (tickCount - askedAt < GuardMilliseconds)
        {
            return false;
        }

        Reset();
        return true;
    }

    /// <summary>Takes the question back, for example when the window is closed.</summary>
    public void Reset() => askedCount = 0;
}
