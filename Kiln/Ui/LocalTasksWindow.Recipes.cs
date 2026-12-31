using EmberTasks.Core.Crafting;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Crafting;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using Kiln;

namespace EmberTasks.Kiln.Ui;

/// <content>Draws the noted and the shared recipes below the task lists.</content>
internal sealed partial class LocalTasksWindow
{
    private const float IngredientTextSize = 16;
    private const float IngredientIconSize = 22;

    // Recipes have no priority, so only "open only" applies to them.
    private readonly TaskListFilter recipeFilter = new();
    private readonly RecipeFolding recipeFolding = new();
    private bool recipesInitialStateApplied;
    private bool sharedRecipesInitialStateApplied;

    /// <summary>Contains what a recipe's row shows and what its controls do. A control without an action is left out.</summary>
    private sealed record RecipeRow(
        Guid Id,
        string Title,
        bool IsCompleted,
        bool IsOnHud,
        IReadOnlyList<(RecipeMaterial Material, MaterialNeed Need)> Needs,
        Action ToggleOnHud,
        Action<bool>? SetCompleted,
        Action<int>? ChangeCrafts,
        Action? Remove,
        Action? Share = null,
        Action<UiDraw>? DrawBases = null,
        bool IsShared = false,
        string ShareHintKey = "recipes.shareHint")
    {
        /// <summary>Gets whether the recipe is open and everything it needs is available.</summary>
        public bool IsReady => !IsCompleted && Needs.Count > 0 && Needs.All(item => item.Need.IsEnough);

        /// <summary>Gets whether the recipe is ready and nothing is missing for the other noted recipes either.</summary>
        public bool IsReadyForAll => IsReady && Needs.All(item => item.Need.Supply == MaterialSupply.EnoughForAll);
    }

    private void DrawRecipeSections(UiDraw ui)
    {
        var shared = sharedRecipes.View;
        var showsShared = settings.EnabledSections.Contains(HudSection.SharedRecipes);

        if (recipes.IsEnabled)
        {
            var totals = recipes.Totals;
            DrawRecipeSection(
                ui,
                recipes.TitleKey,
                HudSection.Recipes,
                ref recipesInitialStateApplied,
                [.. recipes.Items.Select(item => CreateRow(item, totals, showsShared && shared.CanShare))],
                () => DrawOwnBases(ui));
        }

        // Those that the player shared stand among the own ones. An empty section would only take up space.
        var others = showsShared ? sharedRecipes.GetOthers(shared, recipes.Items).ToList() : [];

        if (others.Count > 0)
        {
            DrawRecipeSection(
                ui,
                "recipes.sharedTitle",
                HudSection.SharedRecipes,
                ref sharedRecipesInitialStateApplied,
                [.. others.Select(item => CreateRow(item, shared.CanComplete))]);
        }
    }

    private RecipeRow CreateRow(NotedRecipe item, MaterialTotals totals, bool canShare)
    {
        var id = item.Recipe.Id;
        var entry = sharedRecipes.FindShared(item);
        Action? share = entry is null
            ? canShare ? () => RunSharedRecipeChange(() => sharedRecipes.Share(item, baseChoice.ChosenIds)) : null
            : entry.CanChange ? () => QueueSharedRecipeChange(new(SharedRecipeAction.Remove, entry.Id)) : null;
        return new RecipeRow(
            CreateRowId(id),
            recipes.GetTitle(id, item.Crafts),
            item.IsCompleted,
            item.IsOnHud,
            [.. item.Recipe.Materials.Select(material => (material, totals.GetNeed(material, item.Crafts)))],
            () => QueueRecipeChange(store => store.ToggleOnHud(id)),
            isCompleted => QueueNotedChange(() => sharedRecipes.SetCompleted(id, isCompleted)),
            difference => QueueNotedChange(() => sharedRecipes.ChangeCrafts(id, difference)),
            () => QueueNotedChange(() => sharedRecipes.Remove(id)),
            share,
            entry is null ? null : ui => DrawSharedBases(ui, entry, "bases.countedForOthers"),
            IsShared: entry is not null,
            ShareHintKey: entry is null ? "recipes.shareHint" : "recipes.unshareHint");
    }

    private RecipeRow CreateRow(SharedRecipeEntry item, bool canComplete) => new(
        item.Id,
        recipes.GetTitle(item.RecipeId, item.Crafts),
        item.IsCompleted,
        sharedRecipes.IsOnHud(item.Id),
        [.. item.Materials.Select(material => (material.ToRecipeMaterial(), material.GetNeed(item.Crafts)))],
        () => Client.Post(() => actionError = RefusalText(sharedRecipes.ToggleOnHud(item.Id))),
        canComplete
            ? isCompleted => QueueSharedRecipeChange(new(isCompleted ? SharedRecipeAction.Complete : SharedRecipeAction.Reopen, item.Id))
            : null,
        item.CanChange ? difference => QueueSharedRecipeChange(new(SharedRecipeAction.ChangeCrafts, item.Id, Crafts: difference)) : null,
        item.CanChange ? () => QueueSharedRecipeChange(new(SharedRecipeAction.Remove, item.Id)) : null,
        recipes.IsEnabled && sharedRecipes.CanTakeBack(item) ? () => RunSharedRecipeChange(() => sharedRecipes.TakeBack(item)) : null,
        ui => DrawSharedBases(ui, item, "bases.counted"),
        IsShared: true,
        ShareHintKey: "recipes.takeBackHint");

    private void DrawRecipeSection(
        UiDraw ui,
        string titleKey,
        HudSection section,
        ref bool initialStateApplied,
        IReadOnlyList<RecipeRow> allRows,
        Action? drawBases = null)
    {
        recipeFilter.OpenOnly = settings.ShowsOpenTasksOnly;
        var rows = allRows
            .Where(row => recipeFilter.Shows(row.Id, string.Empty, TaskPriority.Normal, row.IsCompleted))
            .ToList();

        if (!initialStateApplied)
        {
            ui.SetNextItemOpen(true);
            initialStateApplied = true;
        }

        ui.Spacing();
        var sectionStart = ui.Cursor;
        var isOpen = DrawSectionHeading(ui, $"{Text(titleKey)}##{section}");
        DrawSectionEye(ui, sectionStart, section);
        DrawHiddenCount(ui, sectionStart, allRows.Count - rows.Count);

        if (!isOpen)
        {
            return;
        }

        ui.Separator();

        if (allRows.Count == 0)
        {
            using (ui.PushColor(UiColorSlot.Text, ParchmentStyle.FadedInk))
            {
                ui.TextWrapped($"{Text("recipes.empty")} {recipes.KeyName}");
            }
        }
        else if (rows.Count == 0)
        {
            ui.TextDisabled(Text("list.allHidden"));
        }

        foreach (var row in rows)
        {
            DrawRecipe(ui, row, section);
        }

        if (rows.Any(row => !row.IsCompleted))
        {
            drawBases?.Invoke();
        }

        ui.TreePop();
    }

    private void DrawRecipe(UiDraw ui, RecipeRow row, HudSection section)
    {
        var rowStart = ui.Cursor;
        isRowFocused = false;
        var isCompleted = row.IsCompleted;

        if (row.SetCompleted is not null && CompactCheckbox(ui, $"##recipe-completed-{row.Id}", ref isCompleted))
        {
            row.SetCompleted(isCompleted);
        }

        // A ticked-off recipe cannot be shared, so its title may use the space.
        var controlsWidth = RowControlsWidth + ((row.Share is not null || row.IsShared) && !row.IsCompleted ? ShareControlWidth : 0);
        var titleStart = ui.Cursor;
        var interaction = DrawTaskSelectable(
            ui,
            row.Title,
            $"##recipe-{row.Id}",
            rowStart.X,
            isSelected: false,
            row.IsCompleted,
            controlsWidth * ui.Scale,
            row.IsReadyForAll ? ParchmentStyle.EnoughInk : row.IsReady ? ParchmentStyle.EnoughForOneInk : null,
            row.IsReady ? GetReadyHint(row) : null);
        var rowEndY = ui.Cursor.Y;

        if (!row.IsCompleted)
        {
            if (row.Share is not null || row.IsShared)
            {
                PlaceRowControl(ui, titleStart, controlsWidth);
                DrawPeople(ui, row.Id, row.Share, row.IsShared, row.ShareHintKey, interaction.IsRowHovered);
            }

            PlaceRowControl(ui, titleStart, RowControlsWidth);
            DrawHudPin(ui, $"recipe-{row.Id}", row.IsOnHud, section, interaction.IsRowHovered, row.ToggleOnHud);

            if (row.ChangeCrafts is { } changeCrafts)
            {
                PlaceRowControl(ui, titleStart, PriorityControlWidth + DeleteControlWidth);
                DrawCraftsControl(ui, "-", "recipes.fewer", row.Id, step => changeCrafts(-step));
                PlaceRowControl(ui, titleStart, (PriorityControlWidth / 2) + DeleteControlWidth);
                DrawCraftsControl(ui, "+", "recipes.more", row.Id, changeCrafts);
            }
        }

        if (row.Remove is not null)
        {
            PlaceRowControl(ui, titleStart, DeleteControlWidth);
            DrawDeleteControl(ui, $"recipe-{row.Id}", interaction.IsRowHovered, row.Remove);
        }

        ui.SetCursor(rowStart.X, rowEndY);

        if (isRowFocused && row.SetCompleted is { } setCompleted)
        {
            toggleFocusedTask = () => setCompleted(!row.IsCompleted);
        }

        if (interaction.Activated)
        {
            recipeFolding.Toggle(row.Id, row.IsReadyForAll);
        }

        // A recipe that is ready only for itself stays open, so that the player sees what is missing for the others.
        if (!row.IsCompleted && recipeFolding.IsOpen(row.Id, row.IsReadyForAll))
        {
            DrawIngredients(ui, row, titleStart, rowStart.X);
            row.DrawBases?.Invoke(ui);
        }
    }

    /// <summary>Shows which chests count for the noted recipes and lets the player choose the bases.</summary>
    private void DrawOwnBases(UiDraw ui)
    {
        var view = baseChoice.View;
        var chosen = view.Bases.Where(baseChoice.IsChosen).ToList();

        if (!settings.CountsBaseChests || !view.CanChoose || view.Bases.Length == 0)
        {
            if (recipes.CountsChests)
            {
                using (ui.PushColor(UiColorSlot.Text, ParchmentStyle.FadedInk))
                {
                    ui.TextWrapped(Text("recipes.withChests"));
                }
            }

            return;
        }

        var summary = chosen.Count == 0 ? Text("bases.automatic") : string.Join(", ", chosen.Select(GetBaseName));

        if (!DrawBasesHeading(ui, "own", "bases.counted", summary, canOpen: true))
        {
            return;
        }

        DrawBaseCheckbox(ui, "own-automatic", Text("bases.automatic"), chosen.Count == 0, _ =>
            Client.Post(() => actionError = RefusalText(baseChoice.UseAutomatic())));

        foreach (var item in view.Bases)
        {
            DrawBaseCheckbox(ui, $"own-{item.Id}", GetBaseName(item), baseChoice.IsChosen(item), _ =>
                Client.Post(() => actionError = RefusalText(baseChoice.Toggle(item))));
        }

        ui.TreePop();
    }

    /// <summary>Shows which bases count for a shared recipe. Only players who may change the recipe can choose others.</summary>
    private void DrawSharedBases(UiDraw ui, SharedRecipeEntry recipe, string captionKey)
    {
        var view = baseChoice.View;

        if (!view.CanChoose)
        {
            return;
        }

        bool IsCounted(BaseEntry item) => item.AltarIds.Any(recipe.BaseIds.Contains);

        var counted = view.Bases.Where(IsCounted).ToList();
        var summary = counted.Count == 0 ? Text("bases.none") : string.Join(", ", counted.Select(GetBaseName));

        if (!DrawBasesHeading(ui, recipe.Id.ToString(), captionKey, summary, recipe.CanChange))
        {
            return;
        }

        foreach (var item in view.Bases)
        {
            DrawBaseCheckbox(ui, $"{recipe.Id}-{item.Id}", GetBaseName(item), IsCounted(item), isChosen =>
            {
                Guid[] changed = [.. counted.Where(other => other.Id != item.Id).Concat(isChosen ? [item] : []).Select(other => other.Id)];

                // A shared recipe without a base would count nothing, so the last one stays.
                if (changed.Length is > 0 and <= BaseStockReader.MaximumChosenBases)
                {
                    QueueSharedRecipeChange(new(SharedRecipeAction.SetBases, recipe.Id, BaseIds: changed));
                }
            });
        }

        ui.TreePop();
    }

    /// <summary>Draws the line with the counted bases. It opens the choice, which the caller must then close with TreePop.</summary>
    private bool DrawBasesHeading(UiDraw ui, string id, string captionKey, string summary, bool canOpen)
    {
        using (ui.FontSize(IngredientTextSize * window.ContentScale))
        using (ui.PushColor(UiColorSlot.Text, ParchmentStyle.FadedInk))
        using (parchment.TextFont(ui, summary))
        {
            if (!canOpen)
            {
                ui.TextWrapped($"{Text(captionKey)} {summary}");
                return false;
            }

            var start = ui.Cursor;
            var isOpen = ui.TreeNode($"{Text(captionKey)}##bases-{id}");
            var label = ui.LastItem;
            var next = ui.Cursor;
            ParchmentStyle.Tooltip(ui, Text("bases.hint"));

            var width = start.AvailWidth - label.Width - (12 * ui.Scale);
            ui.SetCursor(start.X + label.Width + (6 * ui.Scale), start.Y);
            ui.Text(PinnedTasksLayout.ShortenLine(summary, line => ui.MeasureText(line).Width <= width));
            ui.SetCursor(next.X, next.Y);
            return isOpen;
        }
    }

    private void DrawBaseCheckbox(UiDraw ui, string id, string name, bool isChosen, Action<bool> change)
    {
        using (ui.FontSize(IngredientTextSize * window.ContentScale))
        using (parchment.TextFont(ui, name))
        {
            var start = ui.Cursor;
            var height = ui.MeasureText(name).Height;

            if (parchment.Checkbox(ui, $"##base-{id}", height + (8 * ui.Scale), ref isChosen))
            {
                change(isChosen);
            }

            // The checkbox leaves the cursor beside it.
            ui.SetCursor(ui.Cursor.X, start.Y + (4 * ui.Scale));
            ui.Text(name);
            ui.SetCursor(start.X, start.Y + height + (8 * ui.Scale));
        }
    }

    /// <summary>Returns the name of a base's flame altar, or a short label for an unnamed one.</summary>
    private string GetBaseName(BaseEntry item)
    {
        var name = string.IsNullOrWhiteSpace(item.Name) ? $"{Text("bases.unnamed")} {item.Id.ToString()[..4]}" : item.Name;
        return item.IsCurrent ? $"{name} ({Text("bases.here")})" : name;
    }

    /// <summary>Lists what the recipe needs, with the available stock before the slash.</summary>
    private void DrawIngredients(UiDraw ui, RecipeRow row, UiCursor titleStart, float rowStartX)
    {
        var nameX = titleStart.X + (14 * ui.Scale);
        var countEndX = titleStart.X + titleStart.AvailWidth - ((RowControlsWidth + 6) * ui.Scale);

        using (ui.FontSize(IngredientTextSize * window.ContentScale))
        {
            foreach (var (material, need) in row.Needs)
            {
                var y = ui.Cursor.Y;
                var name = recipes.GetMaterialName(material);
                var color = ParchmentStyle.SupplyInk(need.Supply);
                var hint = GetNeedHint(need);
                float height;
                var iconSize = IngredientIconSize * ui.Scale;

                using (parchment.TextFont(ui, name))
                {
                    height = ui.MeasureText(name).Height;
                    ui.SetCursor(nameX + iconSize + (6 * ui.Scale), y + ((iconSize - height) / 2));
                    ui.Text(color, name);
                    ParchmentStyle.Tooltip(ui, hint);
                }

                using (parchment.TextFont(ui, need.Text))
                {
                    ui.SetCursor(countEndX - ui.MeasureText(need.Text).Width, y + ((iconSize - height) / 2));
                    ui.Text(color, need.Text);
                    ParchmentStyle.Tooltip(ui, hint);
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

    /// <summary>Explains the colour of a ready recipe and names what is missing for the other noted ones.</summary>
    private string GetReadyHint(RecipeRow row)
    {
        if (row.IsReadyForAll)
        {
            return Text(row.Needs.Any(item => item.Need.NeededByAll > 0) ? "recipes.enoughForAll" : "recipes.enough");
        }

        var missing = row.Needs
            .Where(item => item.Need.Supply == MaterialSupply.EnoughForOne)
            .Select(item => $"{recipes.GetMaterialName(item.Material)}: {item.Need.MissingForAll}");
        return $"{Text("recipes.enoughForOne")}\n{Text("recipes.missingForAll")} {string.Join(", ", missing)}";
    }

    /// <summary>Explains the colour and the numbers of an ingredient.</summary>
    private string GetNeedHint(MaterialNeed need)
    {
        var hint = Text(need.Supply switch
        {
            _ when need.Available is null => "recipes.stockUnknown",
            MaterialSupply.EnoughForOne => "recipes.enoughForOne",
            MaterialSupply.EnoughForAll => need.NeededByAll > 0 ? "recipes.enoughForAll" : "recipes.enough",
            _ => "recipes.notEnough"
        });

        return need.IsNeededElsewhere
            ? $"{hint}\n{Text("recipes.neededByAll")} {need.NeededByAll}"
            : hint;
    }

    /// <summary>Draws the people that share an entry, or that show that it is shared and end that.</summary>
    private void DrawPeople(UiDraw ui, Guid id, Action? share, bool isShared, string hintKey, bool isRowHovered)
    {
        if (share is null)
        {
            parchment.SharedMark(ui, ShareControlWidth * ui.Scale, ui.Cursor.FontSize + (8 * ui.Scale));
            ParchmentStyle.Tooltip(ui, Text("recipes.sharedMark"));
            return;
        }

        if (parchment.ShareButton(
            ui,
            $"##share-{id}",
            ShareControlWidth * ui.Scale,
            ui.Cursor.FontSize + (8 * ui.Scale),
            isRowHovered || isRowFocused,
            isShared))
        {
            share();
        }

        isRowFocused |= parchment.IsLastControlFocused;
        ParchmentStyle.Tooltip(ui, isShared ? Text(hintKey) : $"{Text("recipes.share")}: {Text(hintKey)}");
    }

    /// <summary>Returns by how much one click changes the number of crafts, or 0 for a click without a use.</summary>
    internal static int GetCraftsStep(bool isModifierHeld, bool isRightClick) => (isModifierHeld, isRightClick) switch
    {
        (true, true) => 100,
        (true, false) => 10,
        (false, false) => 1,
        _ => 0
    };

    /// <summary>Registers the key that is held for larger steps. The player can choose another one on Kiln's key page.</summary>
    private KeyBinding RegisterCraftsModifier() => KeyBindings.RegisterClickModifier(
        "ember-tasks.larger-crafts-step",
        "Shift",
        Text("key.largerSteps"),
        Text("key.category"));

    private void DrawCraftsControl(UiDraw ui, string symbol, string hintKey, Guid rowId, Action<int> change)
    {
        var wasClicked = ParchmentStyle.InkRepeatButton(
            ui,
            $"{symbol}##crafts-{rowId}",
            PriorityControlWidth / 2 * ui.Scale,
            ui.Cursor.FontSize + (8 * ui.Scale));
        var wasRightClicked = !wasClicked && ui.ItemClicked(UiMouseButton.Right);

        if (wasClicked || wasRightClicked)
        {
            var step = GetCraftsStep(craftsModifier.IsDown, wasRightClicked);

            if (step > 0)
            {
                change(step);
            }
        }

        isRowFocused |= ParchmentStyle.IsSelectedByController(ui.LastItem);
        var modifier = craftsModifier.KeyboardKey;
        ParchmentStyle.Tooltip(ui, modifier.IsNone
            ? Text(hintKey)
            : $"{Text(hintKey)}\n{modifier} + {Text("recipes.leftClick")}: 10\n{modifier} + {Text("recipes.rightClick")}: 100");
    }

    /// <summary>Moves the cursor into the controls at the end of a row.</summary>
    private static void PlaceRowControl(UiDraw ui, UiCursor titleStart, float distanceFromEnd) =>
        ui.SetCursor(titleStart.X + MathF.Max(0, titleStart.AvailWidth - (distanceFromEnd * ui.Scale)), titleStart.Y);

    private void QueueRecipeChange(Action<NotedRecipeStore> change) =>
        Client.Post(() => actionError = RefusalText(recipes.Apply(change)));

    /// <summary>Changes a noted recipe that may be shared, in which case the server may refuse the change.</summary>
    private void QueueNotedChange(Func<TaskOperationResult> change) => Client.Post(() =>
    {
        sharedRecipes.ClearLastError();
        actionError = RefusalText(change());
    });

    private void QueueSharedRecipeChange(SharedRecipeRequest request) => RunSharedRecipeChange(() => sharedRecipes.Change(request));

    private void RunSharedRecipeChange(Action change) => Client.Post(() =>
    {
        actionError = null;
        serverTaskActions.ClearLastError();
        change();
    });

    /// <summary>The filter and the HUD identify noted recipes in the same way as tasks.</summary>
    internal static Guid CreateRowId(uint recipeId) => new(recipeId, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
}
