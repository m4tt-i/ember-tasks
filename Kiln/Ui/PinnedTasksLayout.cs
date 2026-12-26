using EmberTasks.Core.Tasks;

namespace EmberTasks.Kiln.Ui;

/// <summary>Contains one HUD row: its task, the title lines, and its position below the panel's top edge.</summary>
internal sealed record PinnedTaskRow(PinnedTask Task, IReadOnlyList<string> Lines, float Top)
{
    /// <summary>Gets the height of the title lines.</summary>
    public float Height => Lines.Count * PinnedTasksLayout.LineHeight;
}

/// <summary>
/// Decides which pinned tasks fit into the HUD panel. All sizes are panel units at scale 1.
/// </summary>
internal sealed record PinnedTasksLayout(IReadOnlyList<PinnedTaskRow> Rows, int HiddenTaskCount, float Height)
{
    public const float PanelWidth = 330;
    public const float PanelHeight = 308;
    public const float Padding = 12;
    public const float HeaderHeight = 28;
    public const float LineHeight = 21;
    public const float RowGap = 5;
    public const int MaximumTasks = 5;
    public const int MaximumLinesPerTask = 2;

    /// <summary>Creates the layout for the given tasks, which are already in display order.</summary>
    /// <param name="tasks">The open pinned tasks.</param>
    /// <param name="fits">Reports whether one line of text fits the width available for titles.</param>
    public static PinnedTasksLayout Create(IReadOnlyList<PinnedTask> tasks, Func<string, bool> fits)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(fits);

        var rows = new List<PinnedTaskRow>();
        var top = Padding + HeaderHeight;

        foreach (var task in tasks.Take(MaximumTasks))
        {
            var row = new PinnedTaskRow(task, Shorten(TaskTitleLayout.Wrap(task.Title, fits), fits), top);
            rows.Add(row);
            top += row.Height + RowGap;
        }

        var hiddenTaskCount = tasks.Count - rows.Count;
        var height = top + (hiddenTaskCount > 0 ? LineHeight : 0) + Padding;

        return new PinnedTasksLayout(rows, hiddenTaskCount, height);
    }

    private static IReadOnlyList<string> Shorten(IReadOnlyList<string> lines, Func<string, bool> fits)
    {
        if (lines.Count <= MaximumLinesPerTask)
        {
            return lines;
        }

        var lastLine = lines[MaximumLinesPerTask - 1];

        while (lastLine.Length > 0 && !fits(lastLine + "..."))
        {
            // Both halves of a surrogate pair, for example an emoji, are removed together.
            var removed = lastLine.Length > 1 && char.IsLowSurrogate(lastLine[^1]) ? 2 : 1;
            lastLine = lastLine[..^removed];
        }

        return [.. lines.Take(MaximumLinesPerTask - 1), lastLine.TrimEnd() + "..."];
    }
}
