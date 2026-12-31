namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Remembers which entry of the HUD the player selected and how far the HUD is scrolled.
/// </summary>
/// <remarks>
/// Tasks and recipes count as one list. The wheel moves the selection, and the HUD follows it. The place stays until the
/// player scrolls again; it moves back only when entries disappeared and there would otherwise be empty space. The wheel
/// arrives on another thread than the drawing.
/// </remarks>
internal sealed class HudScroll
{
    private int first;
    private int selectedIndex;
    private int requestedSteps;

    /// <summary>Gets whether entries are hidden above or below.</summary>
    public bool HidesEntries { get; private set; }

    /// <summary>Gets the entry a click ticks off, or null while the player selects nothing.</summary>
    public Guid? SelectedId { get; private set; }

    /// <summary>Gets whether the player used the wheel since the last <see cref="Fit"/>.</summary>
    public bool HasRequest => Volatile.Read(ref requestedSteps) != 0;

    /// <summary>Selects an entry further down, or up if the number is negative. Any thread.</summary>
    public void Move(int steps) => Interlocked.Add(ref requestedSteps, steps);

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
        ClearSelection();
    }

    /// <summary>Returns to the first entry, for example in another world.</summary>
    public void Reset()
    {
        Suspend();
        first = 0;
    }

    /// <summary>Applies the wheel and returns the layout for the resulting place.</summary>
    /// <param name="entries">All tasks and recipes in display order.</param>
    /// <param name="isSelecting">Whether an entry is selected. The first visible one is, until the wheel is used.</param>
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
        first = Math.Clamp(first, 0, last);
        var layout = layOut(first);

        if (isSelecting && entries.Count > 0)
        {
            var wanted = FindSelected(entries, last) + steps;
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

            // Below the last entry, the wheel still uncovers ingredients that did not fit.
            for (var further = wanted - last; further > 0 && first < last && hidesEntriesBelow(layout); further--)
            {
                layout = layOut(++first);
            }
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
