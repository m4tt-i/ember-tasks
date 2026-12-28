using EmberTasks.Core.Crafting;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Runtime;
using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <content>Draws the noted recipes below the task lists.</content>
internal sealed partial class LocalTasksWindow
{
    private const float IngredientTextSize = 16;
    private const float IngredientIconSize = 22;

    // Recipes have no priority, so only "open only" applies to them.
    private readonly TaskListFilter recipeFilter = new();
    private readonly HashSet<uint> collapsedRecipeIds = [];
    private bool recipesInitialStateApplied;

    private void DrawRecipeSection(UiDraw ui)
    {
        if (!recipes.IsEnabled)
        {
            return;
        }

        var allItems = recipes.Items;
        recipeFilter.OpenOnly = settings.ShowsOpenTasksOnly;
        var items = allItems
            .Where(item => recipeFilter.Shows(CreateRowId(item.Recipe.Id), string.Empty, TaskPriority.Normal, item.IsCompleted))
            .ToList();

        if (!recipesInitialStateApplied)
        {
            ui.SetNextItemOpen(true);
            recipesInitialStateApplied = true;
        }

        ui.Spacing();
        var sectionStart = ui.Cursor;
        var isOpen = DrawSectionHeading(ui, $"{Text(recipes.TitleKey)}##recipes");
        DrawSectionPin(ui, sectionStart, HudSection.Recipes);
        DrawHiddenCount(ui, sectionStart, allItems.Count - items.Count);

        if (!isOpen)
        {
            return;
        }

        ui.Separator();

        if (allItems.Count == 0)
        {
            using (ui.PushColor(UiColorSlot.Text, ParchmentStyle.FadedInk))
            {
                ui.TextWrapped($"{Text("recipes.empty")} {recipes.KeyName}");
            }
        }
        else if (items.Count == 0)
        {
            ui.TextDisabled(Text("list.allHidden"));
        }

        foreach (var item in items)
        {
            DrawRecipe(ui, item);
        }

        if (recipes.CountsChests && items.Any(item => !item.IsCompleted))
        {
            using (ui.PushColor(UiColorSlot.Text, ParchmentStyle.FadedInk))
            {
                ui.TextWrapped(Text("recipes.withChests"));
            }
        }

        ui.TreePop();
    }

    private void DrawRecipe(UiDraw ui, NotedRecipe item)
    {
        var id = item.Recipe.Id;
        var rowStart = ui.Cursor;
        isRowFocused = false;
        var isCompleted = item.IsCompleted;

        if (CompactCheckbox(ui, $"##recipe-completed-{id}", ref isCompleted))
        {
            QueueRecipeChange(store => store.SetCompleted(id, isCompleted));
        }

        var titleStart = ui.Cursor;
        var interaction = DrawTaskSelectable(
            ui,
            recipes.GetTitle(item),
            $"##recipe-{id}",
            rowStart.X,
            isSelected: false,
            item.IsCompleted,
            RowControlsWidth * ui.Scale);
        var rowEndY = ui.Cursor.Y;

        if (!item.IsCompleted)
        {
            PlaceRowControl(ui, titleStart, RowControlsWidth);
            DrawHudPin(ui, $"recipe-{id}", item.IsOnHud, () => QueueRecipeChange(store => store.ToggleOnHud(id)));
            PlaceRowControl(ui, titleStart, PriorityControlWidth + DeleteControlWidth);
            DrawCraftsControl(ui, "-", "recipes.fewer", id, -1);
            PlaceRowControl(ui, titleStart, (PriorityControlWidth / 2) + DeleteControlWidth);
            DrawCraftsControl(ui, "+", "recipes.more", id, 1);
        }

        PlaceRowControl(ui, titleStart, DeleteControlWidth);
        DrawDeleteControl(
            ui,
            $"recipe-{id}",
            interaction.IsRowHovered,
            () => QueueRecipeChange(store => store.Remove(id)));
        ui.SetCursor(rowStart.X, rowEndY);

        if (isRowFocused)
        {
            toggleFocusedTask = () => QueueRecipeChange(store => store.SetCompleted(id, !item.IsCompleted));
        }

        if (interaction.Activated && !collapsedRecipeIds.Remove(id))
        {
            collapsedRecipeIds.Add(id);
        }

        if (!item.IsCompleted && !collapsedRecipeIds.Contains(id))
        {
            DrawIngredients(ui, item, titleStart, rowStart.X);
        }
    }

    /// <summary>Lists what the recipe needs, with the available stock before the slash.</summary>
    private void DrawIngredients(UiDraw ui, NotedRecipe item, UiCursor titleStart, float rowStartX)
    {
        var nameX = titleStart.X + (14 * ui.Scale);
        var countEndX = titleStart.X + titleStart.AvailWidth - ((RowControlsWidth + 6) * ui.Scale);

        using (ui.FontSize(IngredientTextSize * window.ContentScale))
        {
            foreach (var material in item.Recipe.Materials)
            {
                var need = MaterialNeed.Create(material, item.Crafts, recipes.Stock);
                var y = ui.Cursor.Y;
                var name = recipes.GetMaterialName(material);
                var color = need.IsEnough ? ParchmentStyle.EnoughInk : ParchmentStyle.Ink;
                float height;
                var iconSize = IngredientIconSize * ui.Scale;

                using (parchment.TextFont(ui, name))
                {
                    height = ui.MeasureText(name).Height;
                    ui.SetCursor(nameX + iconSize + (6 * ui.Scale), y + ((iconSize - height) / 2));
                    ui.Text(color, name);
                }

                using (parchment.TextFont(ui, need.Text))
                {
                    ui.SetCursor(countEndX - ui.MeasureText(need.Text).Width, y + ((iconSize - height) / 2));
                    ui.Text(color, need.Text);
                }

                if (material.IsCountable)
                {
                    // The game's own icon, read from the player's game by Kiln.
                    ui.SetCursor(nameX, y);
                    ui.ItemIconTrimmed(new ItemId(material.Options[0].ItemId), iconSize);
                }

                ui.SetCursor(rowStartX, y + MathF.Max(iconSize, height) + (2 * ui.Scale));
            }
        }

        ui.SetCursor(rowStartX, ui.Cursor.Y + (4 * ui.Scale));
    }

    private void DrawCraftsControl(UiDraw ui, string symbol, string hintKey, uint recipeId, int difference)
    {
        if (ParchmentStyle.InkRepeatButton(
            ui,
            $"{symbol}##crafts-{recipeId}",
            PriorityControlWidth / 2 * ui.Scale,
            ui.Cursor.FontSize + (8 * ui.Scale)))
        {
            QueueRecipeChange(store => store.ChangeCrafts(recipeId, difference));
        }

        isRowFocused |= ui.LastItem.Focused;
        ParchmentStyle.Tooltip(ui, Text(hintKey));
    }

    /// <summary>Moves the cursor into the controls at the end of a row.</summary>
    private static void PlaceRowControl(UiDraw ui, UiCursor titleStart, float distanceFromEnd) =>
        ui.SetCursor(titleStart.X + MathF.Max(0, titleStart.AvailWidth - (distanceFromEnd * ui.Scale)), titleStart.Y);

    private void QueueRecipeChange(Action<NotedRecipeStore> change) =>
        Client.Post(() => actionError = RefusalText(recipes.Apply(change)));

    /// <summary>The filter identifies rows as tasks do.</summary>
    private static Guid CreateRowId(uint recipeId) => new(recipeId, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
}
