namespace EmberTasks.Kiln.Ui;

/// <summary>Contains one ingredient as shown on the HUD. The item identifier is 0 when there is no icon.</summary>
internal sealed record RecipeHudLine(string Name, string Count, bool IsEnough, uint ItemId = 0);

/// <summary>Contains one recipe as shown on the HUD.</summary>
/// <param name="IsFolded">Whether only the name is shown, because the recipe has been ready for a moment.</param>
internal sealed record RecipeHudItem(
    Guid Id,
    string Name,
    int Crafts,
    bool IsOpen,
    IReadOnlyList<RecipeHudLine> Lines,
    bool IsShared = false,
    bool CanComplete = true,
    bool IsFolded = false)
{
    /// <summary>Gets whether everything the recipe needs is available.</summary>
    public bool IsReady => Lines.All(line => line.IsEnough);
}

/// <summary>Contains one shown recipe and its position below the panel's top edge.</summary>
/// <param name="HasHeading">Whether the heading of the shared recipes stands above it, below the player's own ones.</param>
/// <param name="HiddenLineCount">How many missing ingredients are not listed because space is short.</param>
internal sealed record RecipeHudRow(
    RecipeHudItem Item,
    string Title,
    IReadOnlyList<RecipeHudLine> Lines,
    float Top,
    float Height,
    bool HasHeading = false,
    int HiddenLineCount = 0);

/// <summary>
/// Decides which noted and shared recipes fit into their space on the HUD. All sizes are panel units at scale 1.
/// </summary>
internal sealed record RecipesLayout(IReadOnlyList<RecipeHudRow> Rows, int HiddenRecipeCount, float Height)
{
    /// <summary>The space for recipes below the tallest tasks.</summary>
    public const float SmallestSpace = 340;

    /// <summary>The most space for recipes, so that a long list does not fill the whole side of the screen.</summary>
    public const float LargestSpace = 460;

    public const float IngredientLineHeight = 20;
    public const float IconSize = 18;
    public const float IconGap = 5;
    public const float CountGap = 10;

    // The most missing ingredients of each recipe that can be tried when not all of them fit.
    private const int MaximumMissingLines = 9;

    /// <summary>Creates the layout for the given recipes, which are already in display order.</summary>
    /// <remarks>
    /// When space is short, ingredients are left out before a whole recipe is: first those of ready recipes, then all
    /// that are complete, and finally missing ones beyond a limit, which the row then counts. Space that is left then goes
    /// to the upper recipes, one ingredient after the other.
    /// </remarks>
    /// <param name="items">The recipes to show.</param>
    /// <param name="measureTitle">Returns the width of a title.</param>
    /// <param name="measureIngredient">Returns the width of an ingredient's name or count.</param>
    /// <param name="textWidth">The width available beside the number of crafts.</param>
    /// <param name="space">The height that must not be exceeded.</param>
    public static RecipesLayout Create(
        IReadOnlyList<RecipeHudItem> items,
        Func<string, float> measureTitle,
        Func<string, float> measureIngredient,
        float textWidth,
        float space = SmallestSpace)
    {
        RecipesLayout CreateWith(Func<RecipeHudItem, IEnumerable<RecipeHudLine>> select) =>
            Create(items, select, measureTitle, measureIngredient, textWidth, space);

        Func<RecipeHudItem, IEnumerable<RecipeHudLine>>[] selections =
        [
            item => item.Lines,
            item => item.IsReady ? [] : item.Lines,
            item => item.Lines.Where(line => !line.IsEnough)
        ];

        foreach (var select in selections)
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

    private static RecipesLayout Create(
        IReadOnlyList<RecipeHudItem> items,
        Func<RecipeHudItem, IEnumerable<RecipeHudLine>> selectLines,
        Func<string, float> measureTitle,
        Func<string, float> measureIngredient,
        float textWidth,
        float space)
    {
        var rows = new List<RecipeHudRow>();
        var top = PinnedTasksLayout.Padding + PinnedTasksLayout.ScopeHeadingHeight;

        foreach (var item in items)
        {
            // The panel's first heading names the first recipe's list, so only a change needs another one.
            var hasHeading = item.IsShared && rows.Count > 0 && !rows[^1].Item.IsShared;
            var rowTop = top + (hasHeading ? PinnedTasksLayout.ScopeHeadingHeight : 0);

            // Space for the note about further recipes is needed unless this is the last one.
            var reserved = PinnedTasksLayout.Padding + PinnedTasksLayout.RowGap
                + (rows.Count == items.Count - 1 ? 0 : PinnedTasksLayout.LineHeight);
            var lines = item.IsFolded ? [] : selectLines(item).ToList();
            var height = PinnedTasksLayout.LineHeight + (lines.Count * IngredientLineHeight);

            if (rowTop + height + reserved > space)
            {
                break;
            }

            var hiddenLineCount = item.Lines.Count(line => !line.IsEnough) - lines.Count(line => !line.IsEnough);
            var titleWidth = textWidth - (hiddenLineCount > 0 ? measureIngredient($"+{hiddenLineCount}") + CountGap : 0);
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
                hiddenLineCount));
            top = rowTop + height + PinnedTasksLayout.RowGap;
        }

        var hiddenCount = items.Count - rows.Count;
        return new RecipesLayout(
            rows,
            hiddenCount,
            top + (hiddenCount > 0 ? PinnedTasksLayout.LineHeight : 0) + PinnedTasksLayout.Padding);
    }
}
