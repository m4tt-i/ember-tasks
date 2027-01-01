using EmberTasks.Core.Crafting;

namespace EmberTasks.Kiln.Ui;

/// <summary>Contains one ingredient as shown on the HUD. The item identifier is 0 when there is no icon.</summary>
/// <param name="IsEnough">Whether the stock is enough for this recipe.</param>
/// <param name="MissingForAll">How many units are missing for all noted recipes together.</param>
internal sealed record RecipeHudLine(string Name, string Count, bool IsEnough, uint ItemId = 0, int MissingForAll = 0)
{
    /// <summary>Gets how far the stock goes.</summary>
    public MaterialSupply Supply => !IsEnough ? MaterialSupply.Missing
        : MissingForAll > 0 ? MaterialSupply.EnoughForOne
        : MaterialSupply.EnoughForAll;
}

/// <summary>Contains one recipe as shown on the HUD.</summary>
/// <param name="IsFolded">Whether only the name is shown, because the recipe has been ready for a moment.</param>
/// <param name="ShowsShortages">Whether a folded recipe names what is missing for the other noted ones.</param>
/// <param name="IsList">Whether this is a common ingredient list of several recipes instead of a recipe.</param>
/// <param name="HasSharedMark">Whether the people at the end of the line show that everyone sees the recipe.</param>
internal sealed record RecipeHudItem(
    Guid Id,
    string Name,
    int Crafts,
    bool IsOpen,
    IReadOnlyList<RecipeHudLine> Lines,
    bool IsShared = false,
    bool CanComplete = true,
    bool IsFolded = false,
    bool ShowsShortages = false,
    bool IsList = false,
    bool HasSharedMark = false)
{
    /// <summary>Gets whether everything the recipe needs is available.</summary>
    public bool IsReady => Lines.All(line => line.IsEnough);

    /// <summary>Gets how far the stock goes for the whole recipe.</summary>
    public MaterialSupply Supply => Lines.Select(line => line.Supply).DefaultIfEmpty(MaterialSupply.EnoughForAll).Min();
}

/// <summary>Contains an ingredient of a folded recipe that is missing for the other noted ones, shown at the end of its line.</summary>
/// <param name="Right">The distance of its end from the end of the line.</param>
/// <param name="TextWidth">The width of the text beside the icon.</param>
internal sealed record RecipeHudShortage(uint ItemId, string Text, float Right, float TextWidth);

/// <summary>Contains one shown recipe and its position below the panel's top edge.</summary>
/// <param name="HasHeading">Whether the heading of the shared recipes, or the line in its place, stands above it, below the player's own ones.</param>
/// <param name="HiddenLineCount">How many ingredients are not listed because space is short, including those that are complete. A folded recipe counts none.</param>
internal sealed record RecipeHudRow(
    RecipeHudItem Item,
    string Title,
    IReadOnlyList<RecipeHudLine> Lines,
    float Top,
    float Height,
    bool HasHeading = false,
    int HiddenLineCount = 0,
    IReadOnlyList<RecipeHudShortage>? Shortages = null);

/// <summary>
/// Decides which noted and shared recipes fit into their space on the HUD. All sizes are panel units at scale 1.
/// </summary>
/// <param name="HiddenRecipeCount">How many further recipes are not shown.</param>
/// <param name="HiddenAbove">How many entries the player scrolled past, if no task stands above. A note names them.</param>
internal sealed record RecipesLayout(IReadOnlyList<RecipeHudRow> Rows, int HiddenRecipeCount, float Height, int HiddenAbove = 0)
{
    /// <summary>Gets whether scrolling down would show more recipes or ingredients.</summary>
    public bool HidesEntries => HiddenRecipeCount > 0 || Rows.Any(row => row.HiddenLineCount > 0);

    /// <summary>The space for recipes below the tallest tasks at the normal text size.</summary>
    public const float SmallestSpace = 340;

    /// <summary>The space for the heading, one name, and the note about further recipes. Large text may leave no more.</summary>
    public const float SpaceForOneName = 105;

    /// <summary>The most space for recipes, so that a long list does not fill the whole side of the screen.</summary>
    public const float LargestSpace = 460;

    public const float IngredientLineHeight = 20;
    public const float IconSize = 18;
    public const float IconGap = 5;
    public const float CountGap = 10;

    // More of them would leave no space for the name of the recipe.
    private const int MaximumShortages = 2;

    // The most missing ingredients of each recipe that can be tried when not all of them fit.
    private const int MaximumMissingLines = 9;

    /// <summary>A layout without recipes, for a place in the list where the tasks above fill the sheet.</summary>
    public static RecipesLayout Empty { get; } = new([], 0, 0);

    /// <summary>Creates the overview of the given recipes, which are already in display order.</summary>
    /// <remarks>
    /// When space is short, ingredients are left out before a whole recipe is: first those of ready recipes, then all
    /// that are complete, and finally missing ones beyond a limit. The row counts what it leaves out. Space that is left then goes
    /// to the upper recipes, one ingredient after the other.
    /// </remarks>
    /// <param name="items">The recipes to show.</param>
    /// <param name="measureTitle">Returns the width of a title.</param>
    /// <param name="measureIngredient">Returns the width of an ingredient's name or count.</param>
    /// <param name="textWidth">The width available beside the number of crafts.</param>
    /// <param name="space">The height that must not be exceeded.</param>
    /// <param name="showsHeadings">Whether the lists have headings. Otherwise only a line separates them.</param>
    /// <param name="hiddenAbove">How many entries the note above the recipes names. There is none for 0.</param>
    /// <param name="hidesComplete">
    /// Whether complete ingredients are left out even if there is space. After scrolling, recipes would otherwise look
    /// different from those at the beginning of the same list.
    /// </param>
    public static RecipesLayout Create(
        IReadOnlyList<RecipeHudItem> items,
        Func<string, float> measureTitle,
        Func<string, float> measureIngredient,
        float textWidth,
        float space = SmallestSpace,
        bool showsHeadings = true,
        int hiddenAbove = 0,
        bool hidesComplete = false)
    {
        RecipesLayout CreateWith(Func<RecipeHudItem, IEnumerable<RecipeHudLine>> select) =>
            Create(items, select, measureTitle, measureIngredient, textWidth, space, showsHeadings, hiddenAbove);

        Func<RecipeHudItem, IEnumerable<RecipeHudLine>>[] selections =
        [
            item => item.Lines,
            item => item.IsReady ? [] : item.Lines,
            item => item.Lines.Where(line => !line.IsEnough)
        ];

        foreach (var select in hidesComplete ? selections[^1..] : selections)
        {
            if (CreateWith(select) is { HiddenRecipeCount: 0 } complete)
            {
                return complete;
            }
        }

        var limits = items.ToDictionary(item => item.Id, _ => MaximumMissingLines);
        RecipesLayout CreateLimited() => CreateWith(item => item.Lines.Where(line => !line.IsEnough).Take(limits[item.Id]));
        var layout = CreateLimited();

        for (var limit = MaximumMissingLines - 1; limit >= 1 && layout.HiddenRecipeCount > 0; limit--)
        {
            foreach (var item in items)
            {
                limits[item.Id] = limit;
            }

            layout = CreateLimited();
        }

        // The same limit for all usually leaves some space, which is enough for further ingredients of single recipes.
        var hiddenCount = layout.HiddenRecipeCount;

        foreach (var item in layout.Rows.Select(row => row.Item).ToList())
        {
            while (limits[item.Id] < item.Lines.Count(line => !line.IsEnough))
            {
                limits[item.Id]++;

                if (CreateLimited() is var larger && larger.HiddenRecipeCount > hiddenCount)
                {
                    limits[item.Id]--;
                    break;
                }

                layout = larger;
            }
        }

        return layout;
    }

    /// <summary>Creates the part of the whole list that is shown after scrolling. Every recipe lists all its ingredients.</summary>
    /// <remarks>
    /// The sheet may cut off the ingredients of the last recipe, which then counts the rest. Without space for any recipe
    /// below the tasks, the layout is <see cref="Empty"/>.
    /// </remarks>
    /// <param name="items">The recipes from the first one shown.</param>
    /// <param name="measureTitle">Returns the width of a title.</param>
    /// <param name="measureIngredient">Returns the width of an ingredient's name or count.</param>
    /// <param name="textWidth">The width available beside the number of crafts.</param>
    /// <param name="space">The height that the tasks leave on the sheet.</param>
    /// <param name="showsHeadings">Whether the lists have headings. Otherwise only a line separates them.</param>
    /// <param name="hiddenAbove">How many entries the note above the recipes names. There is none for 0.</param>
    /// <param name="isBelowTasks">Whether tasks stand above. Otherwise, at least one recipe is shown in any case.</param>
    public static RecipesLayout CreateScrolled(
        IReadOnlyList<RecipeHudItem> items,
        Func<string, float> measureTitle,
        Func<string, float> measureIngredient,
        float textWidth,
        float space,
        bool showsHeadings,
        int hiddenAbove,
        bool isBelowTasks)
    {
        var created = Create(items, item => item.Lines, measureTitle, measureIngredient, textWidth, space, showsHeadings, hiddenAbove, isScrolled: true, isBelowTasks);

        return created.Rows.Count == 0 ? Empty
            : created.HiddenRecipeCount > 0 ? created with { Height = MathF.Max(created.Height, space) }
            : created;
    }

    private static RecipesLayout Create(
        IReadOnlyList<RecipeHudItem> items,
        Func<RecipeHudItem, IEnumerable<RecipeHudLine>> selectLines,
        Func<string, float> measureTitle,
        Func<string, float> measureIngredient,
        float textWidth,
        float space,
        bool showsHeadings,
        int hiddenAbove = 0,
        bool isScrolled = false,
        bool isBelowTasks = false)
    {
        var rows = new List<RecipeHudRow>();
        var top = PinnedTasksLayout.Padding
            + (hiddenAbove > 0 ? PinnedTasksLayout.LineHeight : 0)
            + (showsHeadings ? PinnedTasksLayout.ScopeHeadingHeight : 0);
        var changeHeight = showsHeadings ? PinnedTasksLayout.ScopeHeadingHeight : PinnedTasksLayout.SeparatorHeight;

        foreach (var item in items)
        {
            // The panel's first heading names the first recipe's list, so only a change needs another one.
            var hasHeading = item.IsShared && rows.Count > 0 && !rows[^1].Item.IsShared;
            var rowTop = top + (hasHeading ? changeHeight : 0);

            // Space for the note about further recipes is needed unless this is the last one.
            var reserved = PinnedTasksLayout.Padding + PinnedTasksLayout.RowGap
                + (rows.Count == items.Count - 1 ? 0 : PinnedTasksLayout.LineHeight);
            var lines = item.IsFolded ? [] : selectLines(item).ToList();

            // At the top of the sheet, a recipe must appear in any case. Elsewhere, a name without any ingredient says too little.
            var isForced = isScrolled && rows.Count == 0 && !isBelowTasks;

            if (isScrolled)
            {
                var fittingCount = (int)MathF.Floor((space - rowTop - PinnedTasksLayout.LineHeight - reserved) / IngredientLineHeight);

                if (fittingCount > 0 || isForced)
                {
                    lines = [.. lines.Take(Math.Max(0, fittingCount))];
                }
            }

            var height = PinnedTasksLayout.LineHeight + (lines.Count * IngredientLineHeight);

            if (rowTop + height + reserved > space && !isForced)
            {
                break;
            }

            var hiddenLineCount = item.IsFolded ? 0 : item.Lines.Count - lines.Count;
            var (shortages, shortagesWidth) = CreateShortages(item, measureIngredient);
            var titleWidth = textWidth - (item.HasSharedMark ? PinnedTasksLayout.SharedMarkWidth : 0) - shortagesWidth - (hiddenLineCount > 0 ? measureIngredient($"+{hiddenLineCount}") + CountGap : 0);
            rows.Add(new RecipeHudRow(
                item,
                PinnedTasksLayout.ShortenLine(item.Name, line => measureTitle(line) <= titleWidth),
                [.. lines.Select(line => line with
                {
                    Name = PinnedTasksLayout.ShortenLine(
                        line.Name,
                        name => measureIngredient(name) <= textWidth - measureIngredient(line.Count) - CountGap - IconSize - IconGap)
                })],
                rowTop,
                height,
                hasHeading,
                hiddenLineCount,
                shortages));
            top = rowTop + height + PinnedTasksLayout.RowGap;
        }

        var hiddenCount = items.Count - rows.Count;
        return new RecipesLayout(
            rows,
            hiddenCount,
            top + (hiddenCount > 0 ? PinnedTasksLayout.LineHeight : 0) + PinnedTasksLayout.Padding,
            hiddenAbove);
    }

    /// <summary>Places the greatest shortages of a folded recipe beside each other and returns the width they take.</summary>
    private static (IReadOnlyList<RecipeHudShortage> Shortages, float Width) CreateShortages(RecipeHudItem item, Func<string, float> measure)
    {
        var shortages = new List<RecipeHudShortage>();
        var width = 0f;

        if (item is not { IsFolded: true, ShowsShortages: true, IsOpen: true })
        {
            return (shortages, width);
        }

        foreach (var line in item.Lines
            .Where(line => line.Supply == MaterialSupply.EnoughForOne)
            .OrderByDescending(line => line.MissingForAll)
            .Take(MaximumShortages))
        {
            var text = $"-{line.MissingForAll}";
            var textWidth = measure(text);
            shortages.Add(new RecipeHudShortage(line.ItemId, text, width, textWidth));
            width += textWidth + IconGap + IconSize + CountGap;
        }

        return (shortages, width);
    }
}
