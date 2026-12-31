namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Remembers how far the player scrolled the HUD, and decides which entry it shows first.
/// </summary>
/// <remarks>
/// Tasks and recipes count as one list. The place stays until the player scrolls again; it moves back only when entries
/// disappeared and there would otherwise be empty space. The wheel arrives on another thread than the drawing.
/// </remarks>
internal sealed class HudScroll
{
    private int first;
    private int requestedSteps;
    private volatile bool canScroll;

    /// <summary>Gets whether entries are hidden, so that the wheel has something to do. Any thread.</summary>
    public bool CanScroll => canScroll;

    /// <summary>Gets whether the player scrolled since the last <see cref="Fit"/>.</summary>
    public bool HasRequest => Volatile.Read(ref requestedSteps) != 0;

    /// <summary>Scrolls down by a number of entries, or up if it is negative. Any thread.</summary>
    public void Move(int steps)
    {
        if (canScroll)
        {
            Interlocked.Add(ref requestedSteps, steps);
        }
    }

    /// <summary>Leaves the wheel to the game while the HUD is not shown. The place is kept.</summary>
    public void Suspend()
    {
        canScroll = false;
        Interlocked.Exchange(ref requestedSteps, 0);
    }

    /// <summary>Returns to the first entry, for example in another world.</summary>
    public void Reset()
    {
        Suspend();
        first = 0;
    }

    /// <summary>Applies what the player scrolled and returns the layout for the resulting place.</summary>
    /// <param name="entryCount">The number of all tasks and recipes.</param>
    /// <param name="mayFillSpace">Whether the place may move back when space became free.</param>
    /// <param name="layOut">Creates the layout that begins with a certain entry.</param>
    /// <param name="hidesEntriesBelow">Returns whether something did not fit into a layout.</param>
    public TLayout Fit<TLayout>(int entryCount, bool mayFillSpace, Func<int, TLayout> layOut, Func<TLayout, bool> hidesEntriesBelow)
    {
        var last = Math.Max(0, entryCount - 1);
        var steps = Interlocked.Exchange(ref requestedSteps, 0);
        first = Math.Clamp(first + Math.Min(steps, 0), 0, last);
        var layout = layOut(first);

        // Scrolling ends as soon as everything below is visible.
        for (; steps > 0 && first < last && hidesEntriesBelow(layout); steps--)
        {
            layout = layOut(++first);
        }

        while (mayFillSpace && first > 0 && layOut(first - 1) is var earlier && !hidesEntriesBelow(earlier))
        {
            layout = earlier;
            first--;
        }

        canScroll = first > 0 || (first < last && hidesEntriesBelow(layout));
        return layout;
    }
}
