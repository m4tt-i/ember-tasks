using EmberTasks.Core.Tasks;

namespace EmberTasks.Kiln.Ui;

/// <summary>Contains one HUD row: its task, the title lines, and its position below the panel's top edge.</summary>
internal sealed record PinnedTaskRow(PinnedTask Task, IReadOnlyList<string> Lines, float Top)
{
    /// <summary>Gets the height of the title lines.</summary>
    public float Height => Lines.Count * PinnedTasksLayout.LineHeight;
}

/// <summary>Contains the heading or, without headings, the line above the tasks of one list, and its position below the panel's top edge.</summary>
internal sealed record PinnedTaskHeading(PinnedTaskScope Scope, float Top);

/// <summary>
/// Decides which pinned tasks fit into the HUD panel. All sizes are panel units at scale 1.
/// </summary>
internal sealed record PinnedTasksLayout(
    IReadOnlyList<PinnedTaskHeading> Headings,
    IReadOnlyList<PinnedTaskRow> Rows,
    int HiddenTaskCount,
    float Height)
{
    /// <summary>The width of the panel at the normal text size. See <see cref="GetTextWidth"/> for other sizes.</summary>
    public const float PanelWidth = 330;
    public const float PanelHeight = 336;

    /// <summary>The space above and below the contents, inside the torn edges of the sheet.</summary>
    public const float Padding = 15;

    /// <summary>The space beside the contents, inside the torn edges of the sheet.</summary>
    public const float SidePadding = 20;
    public const float ScopeHeadingHeight = 24;

    /// <summary>The space for the line between two lists, which replaces the headings.</summary>
    public const float SeparatorHeight = 8;

    /// <summary>How far the line between two lists stands above the next entry: in the middle of the gap.</summary>
    public const float SeparatorDistance = (SeparatorHeight + RowGap) / 2;

    /// <summary>The width that the people at the end of a shared entry's first line take, with the gap before them.</summary>
    public const float SharedMarkWidth = 22;
    public const float LineHeight = 21;
    public const float RowGap = 5;
    public const int MaximumTasks = 5;
    public const int MaximumLinesPerTask = 2;

    /// <summary>Returns the width for texts beside the marks. Larger text leaves fewer units, because the panel keeps its width.</summary>
    public static float GetTextWidth(float textScale) => (PanelWidth / textScale) - (2 * SidePadding) - PinnedTasksHud.MarksWidth;

    /// <summary>Creates the layout for the given tasks, which are already in display order.</summary>
    /// <param name="tasks">The open pinned tasks.</param>
    /// <param name="fits">Reports whether one line of text fits the width available for titles.</param>
    /// <param name="showsHeadings">Whether every list has a heading. Otherwise only a line separates the lists.</param>
    /// <param name="fitsBesideMark">Reports the same for a title beside the people of a shared task.</param>
    public static PinnedTasksLayout Create(
        IReadOnlyList<PinnedTask> tasks,
        Func<string, bool> fits,
        bool showsHeadings = true,
        Func<string, bool>? fitsBesideMark = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(fits);

        var rows = new List<PinnedTaskRow>();
        var top = Padding;

        var headings = new List<PinnedTaskHeading>();

        // The most important tasks are chosen before grouping, so one long list cannot push out the other.
        foreach (var group in tasks.Take(MaximumTasks).GroupBy(task => task.Scope).OrderBy(group => group.Key))
        {
            if (showsHeadings)
            {
                headings.Add(new PinnedTaskHeading(group.Key, top));
                top += ScopeHeadingHeight;
            }
            else if (rows.Count > 0)
            {
                top += SeparatorHeight;
                headings.Add(new PinnedTaskHeading(group.Key, top - SeparatorDistance));
            }

            foreach (var task in group)
            {
                var fitsTask = task.BelongsToEveryone ? fitsBesideMark ?? fits : fits;
                var row = new PinnedTaskRow(task, Shorten(TaskTitleLayout.Wrap(task.Title, fitsTask), fitsTask), top);
                rows.Add(row);
                top += row.Height + RowGap;
            }
        }

        var hiddenTaskCount = tasks.Count - rows.Count;
        var height = top + (hiddenTaskCount > 0 ? LineHeight : 0) + Padding;

        return new PinnedTasksLayout(headings, rows, hiddenTaskCount, height);
    }

    private static IReadOnlyList<string> Shorten(IReadOnlyList<string> lines, Func<string, bool> fits)
    {
        if (lines.Count <= MaximumLinesPerTask)
        {
            return lines;
        }

        return [.. lines.Take(MaximumLinesPerTask - 1), Cut(lines[MaximumLinesPerTask - 1], fits)];
    }

    /// <summary>Returns a text that fits one line, with dots in place of a removed end.</summary>
    internal static string ShortenLine(string line, Func<string, bool> fits) => fits(line) ? line : Cut(line, fits);

    private static string Cut(string line, Func<string, bool> fits)
    {
        var lastLine = line;

        while (lastLine.Length > 0 && !fits(lastLine + "..."))
        {
            // Both halves of a surrogate pair, for example an emoji, are removed together.
            var removed = lastLine.Length > 1 && char.IsLowSurrogate(lastLine[^1]) ? 2 : 1;
            lastLine = lastLine[..^removed];
        }

        return lastLine.TrimEnd() + "...";
    }
}
