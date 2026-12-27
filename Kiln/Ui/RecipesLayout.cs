namespace EmberTasks.Kiln.Ui;

/// <summary>Contains one ingredient as shown on the HUD. The item identifier is 0 when there is no icon.</summary>
internal sealed record RecipeHudLine(string Name, string Count, bool IsEnough, uint ItemId = 0);

/// <summary>Contains one recipe as shown on the HUD.</summary>
internal sealed record RecipeHudItem(uint Id, string Name, int Crafts, bool IsOpen, IReadOnlyList<RecipeHudLine> Lines)
{
    /// <summary>Gets whether the player carries everything the recipe needs.</summary>
    public bool IsReady => Lines.All(line => line.IsEnough);
}

/// <summary>Contains one shown recipe and its position below the panel's top edge.</summary>
internal sealed record RecipeHudRow(RecipeHudItem Item, string Title, IReadOnlyList<RecipeHudLine> Lines, float Top, float Height);

/// <summary>
/// Decides which noted recipes fit into their HUD panel. All sizes are panel units at scale 1.
/// </summary>
internal sealed record RecipesLayout(IReadOnlyList<RecipeHudRow> Rows, int HiddenRecipeCount, float Height)
{
    public const float PanelHeight = 260;
    public const float IngredientLineHeight = 20;
    public const float IconSize = 18;
    public const float IconGap = 5;
    public const float CountGap = 10;

    /// <summary>Creates the layout for the given recipes, which are already in display order.</summary>
    /// <param name="items">The recipes to show.</param>
    /// <param name="measureTitle">Returns the width of a title.</param>
    /// <param name="measureIngredient">Returns the width of an ingredient's name or count.</param>
    /// <param name="textWidth">The width available beside the number of crafts.</param>
    public static RecipesLayout Create(
        IReadOnlyList<RecipeHudItem> items,
        Func<string, float> measureTitle,
        Func<string, float> measureIngredient,
        float textWidth)
    {
        var rows = new List<RecipeHudRow>();
        var top = PinnedTasksLayout.Padding + PinnedTasksLayout.ScopeHeadingHeight;

        foreach (var item in items)
        {
            // Space for the note about further recipes is needed unless this is the last one.
            var reserved = PinnedTasksLayout.Padding + PinnedTasksLayout.RowGap
                + (rows.Count == items.Count - 1 ? 0 : PinnedTasksLayout.LineHeight);
            var freeLines = (int)MathF.Floor((PanelHeight - reserved - top - PinnedTasksLayout.LineHeight) / IngredientLineHeight);

            var lines = item.Lines;

            if (item.IsReady && lines.Count > freeLines)
            {
                // Nothing more has to be gathered, so the name is enough when space is short.
                lines = [];
            }

            if (freeLines < 0 || (rows.Count > 0 && lines.Count > freeLines))
            {
                break;
            }

            if (lines.Count > freeLines)
            {
                // Missing ingredients matter most when even the first recipe is too long.
                lines = [.. lines.OrderBy(line => line.IsEnough).Take(freeLines)];
            }

            var height = PinnedTasksLayout.LineHeight + (lines.Count * IngredientLineHeight);
            rows.Add(new RecipeHudRow(
                item,
                PinnedTasksLayout.ShortenLine(item.Name, line => measureTitle(line) <= textWidth),
                [.. lines.Select(line => line with
                {
                    Name = PinnedTasksLayout.ShortenLine(
                        line.Name,
                        name => measureIngredient(name) <= textWidth - measureIngredient(line.Count) - CountGap - IconSize - IconGap)
                })],
                top,
                height));
            top += height + PinnedTasksLayout.RowGap;
        }

        var hiddenCount = items.Count - rows.Count;
        return new RecipesLayout(
            rows,
            hiddenCount,
            top + (hiddenCount > 0 ? PinnedTasksLayout.LineHeight : 0) + PinnedTasksLayout.Padding);
    }
}
