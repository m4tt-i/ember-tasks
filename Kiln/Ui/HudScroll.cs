namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Remembers which entry of the HUD the player selected and how far the HUD is scrolled.
/// </summary>
/// <remarks>
/// Tasks and recipes count as one list. The wheel moves the whole list. Without a pointer, the movement of the mouse moves a
/// selection, which the list follows. The place stays until the player scrolls again; it moves back only when entries
/// disappeared and there would otherwise be empty space. The input arrives on another thread than the drawing.
/// </remarks>
internal sealed class HudScroll
{
    private int first;
    private int selectedIndex;
    private int requestedSteps;
    private int requestedNotches;

    /// <summary>Gets whether entries are hidden above or below.</summary>
    public bool HidesEntries { get; private set; }

    /// <summary>Gets whether entries are hidden above.</summary>
    public bool IsScrolled => first > 0;

    /// <summary>Gets the entry a click ticks off, or null while the player selects nothing.</summary>
    public Guid? SelectedId { get; private set; }

    /// <summary>Gets whether the player scrolled or selected since the last <see cref="Fit"/>.</summary>
    public bool HasRequest => Volatile.Read(ref requestedSteps) != 0 || Volatile.Read(ref requestedNotches) != 0;

    /// <summary>Selects an entry further down, or up if the number is negative. Any thread.</summary>
    public void Move(int steps) => Interlocked.Add(ref requestedSteps, steps);

    /// <summary>Moves the whole list down by a number of entries, or up if it is negative. Any thread.</summary>
    public void Scroll(int notches) => Interlocked.Add(ref requestedNotches, notches);

    /// <summary>Ends the selection. The place is kept.</summary>
    public void ClearSelection()
    {
        SelectedId = null;
        Interlocked.Exchange(ref requestedSteps, 0);
    }

    /// <summary>Forgets everything but the place while the HUD is not shown.</summary>
    public void Suspend()
    {
        HidesEntries = false;
        Interlocked.Exchange(ref requestedNotches, 0);
        ClearSelection();
    }

    /// <summary>Returns to the first entry, for example in another world.</summary>
    public void Reset()
    {
        Suspend();
        first = 0;
    }

    /// <summary>Applies the input and returns the layout for the resulting place.</summary>
    /// <param name="entries">All tasks and recipes in display order.</param>
    /// <param name="isSelecting">Whether an entry is selected. The first visible one is, until the player moves the selection.</param>
    /// <param name="mayFillSpace">Whether the place may move back when space became free.</param>
    /// <param name="layOut">Creates the layout that begins with a certain entry.</param>
    /// <param name="isShown">Returns whether a layout contains an entry.</param>
    /// <param name="hidesEntriesBelow">Returns whether something did not fit into a layout.</param>
    public TLayout Fit<TLayout>(
        IReadOnlyList<Guid> entries,
        bool isSelecting,
        bool mayFillSpace,
        Func<int, TLayout> layOut,
        Func<TLayout, Guid, bool> isShown,
        Func<TLayout, bool> hidesEntriesBelow)
    {
        var last = Math.Max(0, entries.Count - 1);
        var steps = Interlocked.Exchange(ref requestedSteps, 0);
        var notches = Interlocked.Exchange(ref requestedNotches, 0);
        first = Math.Clamp(first + Math.Min(notches, 0), 0, last);
        var layout = layOut(first);

        // Scrolling ends as soon as everything below is visible.
        void MoveDown(int count)
        {
            for (; count > 0 && first < last && hidesEntriesBelow(layout); count--)
            {
                layout = layOut(++first);
            }
        }

        MoveDown(notches);

        if (isSelecting && entries.Count > 0)
        {
            var wanted = FindSelected(entries, last);

            // The wheel can move the selected entry out of view. The nearest visible one takes its place.
            if (notches != 0)
            {
                wanted = Math.Max(wanted, first);

                while (wanted > first && !isShown(layout, entries[wanted]))
                {
                    wanted--;
                }
            }

            wanted += steps;
            selectedIndex = Math.Clamp(wanted, 0, last);
            SelectedId = entries[selectedIndex];

            if (selectedIndex < first)
            {
                layout = layOut(first = selectedIndex);
            }

            while (first < selectedIndex && !isShown(layout, entries[selectedIndex]))
            {
                layout = layOut(++first);
            }

            // Below the last entry, going down still uncovers ingredients that did not fit.
            MoveDown(wanted - last);
        }
        else
        {
            SelectedId = null;
        }

        while (mayFillSpace && first > 0 && layOut(first - 1) is var earlier && !hidesEntriesBelow(earlier))
        {
            layout = earlier;
            first--;
        }

        HidesEntries = first > 0 || (first < last && hidesEntriesBelow(layout));
        return layout;
    }

    /// <summary>Follows the selected entry when others come or go. If it is gone itself, its neighbour takes its place.</summary>
    private int FindSelected(IReadOnlyList<Guid> entries, int last)
    {
        if (SelectedId is not { } id)
        {
            return first;
        }

        for (var index = 0; index < entries.Count; index++)
        {
            if (entries[index] == id)
            {
                return index;
            }
        }

        return Math.Min(selectedIndex, last);
    }
}
