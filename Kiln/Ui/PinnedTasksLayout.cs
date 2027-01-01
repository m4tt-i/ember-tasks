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
/// <param name="HiddenCount">How many entries are not shown below the rows: further tasks, and after scrolling also the recipes.</param>
/// <param name="HiddenAbove">How many tasks the player scrolled past. A note above the rows names them.</param>
internal sealed record PinnedTasksLayout(
    IReadOnlyList<PinnedTaskHeading> Headings,
    IReadOnlyList<PinnedTaskRow> Rows,
    int HiddenCount,
    float Height,
    int HiddenAbove = 0)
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

    /// <summary>Creates the overview of the most important tasks, which is shown until the player opens the whole list.</summary>
    /// <param name="tasks">The open pinned tasks, the most important ones first.</param>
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

        // The most important tasks are chosen before grouping, so one long list cannot push out the other.
        return Create([.. tasks.Take(MaximumTasks).OrderBy(task => task.Scope)], tasks.Count, fits, showsHeadings, fitsBesideMark ?? fits);
    }

    /// <summary>Creates the visible part of the whole list. It contains as many tasks as fit.</summary>
    /// <param name="tasks">The open pinned tasks in the order of <see cref="Order"/>.</param>
    /// <param name="first">How many tasks the player scrolled past.</param>
    /// <param name="sheetHeight">The height that the sheet keeps while the player scrolls.</param>
    /// <param name="recipeCount">How many recipes follow the tasks.</param>
    /// <param name="fits">Reports whether one line of text fits the width available for titles.</param>
    /// <param name="showsHeadings">Whether every list has a heading. Otherwise only a line separates the lists.</param>
    /// <param name="fitsBesideMark">Reports the same for a title beside the people of a shared task.</param>
    public static PinnedTasksLayout CreateScrolled(
        IReadOnlyList<PinnedTask> tasks,
        int first,
        float sheetHeight,
        int recipeCount,
        Func<string, bool> fits,
        bool showsHeadings = true,
        Func<string, bool>? fitsBesideMark = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(fits);

        var created = Create([.. tasks.Skip(first)], tasks.Count - first, fits, showsHeadings, fitsBesideMark ?? fits, first, sheetHeight, recipeCount);

        // Recipes come only after the last task, so a task that does not fit hides them all.
        return created.HiddenCount > 0 ? created.HideRecipes(recipeCount, sheetHeight) : created;
    }

    /// <summary>Creates the overview from a place the player scrolled to, which is shown once the key is released.</summary>
    /// <param name="tasks">The open pinned tasks in the order of <see cref="Order"/>.</param>
    /// <param name="first">How many tasks the player scrolled past.</param>
    /// <param name="space">The height that the tasks may take on the sheet.</param>
    /// <param name="fits">Reports whether one line of text fits the width available for titles.</param>
    /// <param name="showsHeadings">Whether every list has a heading. Otherwise only a line separates the lists.</param>
    /// <param name="fitsBesideMark">Reports the same for a title beside the people of a shared task.</param>
    public static PinnedTasksLayout CreateScrolledOverview(
        IReadOnlyList<PinnedTask> tasks,
        int first,
        float space,
        Func<string, bool> fits,
        bool showsHeadings = true,
        Func<string, bool>? fitsBesideMark = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(fits);

        return Create([.. tasks.Skip(first).Take(MaximumTasks)], tasks.Count - first, fits, showsHeadings, fitsBesideMark ?? fits, first, space);
    }

    /// <summary>Counts the recipes in the note below the tasks, which stands at the lower edge of the sheet.</summary>
    public PinnedTasksLayout HideRecipes(int recipeCount, float sheetHeight) =>
        this with { HiddenCount = HiddenCount + recipeCount, Height = MathF.Max(Height, sheetHeight) };

    private static PinnedTasksLayout Create(
        IReadOnlyList<PinnedTask> tasks,
        int taskCount,
        Func<string, bool> fits,
        bool showsHeadings,
        Func<string, bool> fitsBesideMark,
        int first = 0,
        float sheetHeight = float.PositiveInfinity,
        int recipeCount = 0)
    {
        var rows = new List<PinnedTaskRow>();
        var headings = new List<PinnedTaskHeading>();

        // The note about the tasks above takes one line.
        var top = Padding + (first > 0 ? LineHeight : 0);

        foreach (var task in tasks)
        {
            var isNewGroup = rows.Count == 0 || rows[^1].Task.Scope != task.Scope;
            var gap = !isNewGroup ? 0 : showsHeadings ? ScopeHeadingHeight : rows.Count > 0 ? SeparatorHeight : 0;
            var fitsTask = task.BelongsToEveryone ? fitsBesideMark : fits;
            var row = new PinnedTaskRow(task, Shorten(TaskTitleLayout.Wrap(task.Title, fitsTask), fitsTask), top + gap);
            var end = row.Top + row.Height + RowGap;

            // Every entry but the last one of the whole list leaves space for the note about those below.
            var note = rows.Count == taskCount - 1 && recipeCount == 0 ? 0 : LineHeight;

            if (rows.Count > 0 && end + note + Padding > sheetHeight)
            {
                break;
            }

            if (gap > 0)
            {
                headings.Add(new PinnedTaskHeading(
                    task.Scope,
                    showsHeadings ? top : row.Top - SeparatorDistance));
            }

            rows.Add(row);
            top = end;
        }

        var hiddenCount = taskCount - rows.Count;
        var height = top + (hiddenCount > 0 ? LineHeight : 0) + Padding;

        return new PinnedTasksLayout(headings, rows, hiddenCount, height, first);
    }

    /// <summary>Puts all tasks into the order in which the player scrolls through them.</summary>
    /// <remarks>
    /// Every list is one group. Those in the overview come first, so that the first task is the same as there.
    /// </remarks>
    public static IReadOnlyList<PinnedTask> Order(IReadOnlyList<PinnedTask> tasks)
    {
        var scopesInOverview = tasks.Take(MaximumTasks).Select(task => task.Scope).ToHashSet();
        return [.. tasks.OrderBy(task => !scopesInOverview.Contains(task.Scope)).ThenBy(task => task.Scope)];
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
