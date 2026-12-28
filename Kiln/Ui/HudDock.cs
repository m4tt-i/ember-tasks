namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Places the recipes directly below the pinned tasks on one common sheet. All sizes are panel units at scale 1.
/// </summary>
/// <param name="RecipesTop">Where the recipes begin below the sheet's top edge.</param>
/// <param name="Height">The height of the whole sheet.</param>
internal readonly record struct HudDock(float RecipesTop, float Height)
{
    /// <summary>The height of the panel: the tallest tasks and the space that recipes have in any case.</summary>
    public const float PanelHeight = PinnedTasksLayout.PanelHeight + RecipesLayout.SmallestSpace - PinnedTasksLayout.Padding;

    /// <summary>
    /// The point of the panel that its position refers to, as a share of the height. It is the former middle of the
    /// tasks' own panel, so that a place chosen by the player before the recipes were docked is kept.
    /// </summary>
    public const float PivotY = PinnedTasksLayout.PanelHeight / 2 / PanelHeight;

    /// <summary>Creates the placement for the heights of both parts. A part without contents has the height 0.</summary>
    public static HudDock Create(float tasksHeight, float recipesHeight)
    {
        var top = GetRecipesTop(tasksHeight);
        return new HudDock(top, recipesHeight > 0 ? top + recipesHeight : tasksHeight);
    }

    /// <summary>Returns how high the recipes may be below tasks of the given height.</summary>
    public static float GetRecipeSpace(float tasksHeight) =>
        Math.Clamp(PanelHeight - GetRecipesTop(tasksHeight), RecipesLayout.SmallestSpace, RecipesLayout.LargestSpace);

    // Both parts have an inner margin. Between them, one is enough.
    private static float GetRecipesTop(float tasksHeight) => MathF.Max(0, tasksHeight - PinnedTasksLayout.Padding);
}
