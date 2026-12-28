using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Crafting;
using EmberTasks.Kiln.Runtime;
using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Shows the noted recipes and their missing ingredients in a panel of their own, in the style of the pinned tasks.
/// </summary>
/// <remarks><see cref="PinnedTasksHud"/> owns the mouse pointer and offers this panel's click areas with its own.</remarks>
internal sealed class RecipesHud : IDisposable
{
    private const float IngredientTextSize = 15;
    private const float SmallCraftsTextSize = 13;

    // Below the tallest pinned-task panel at the same screen edge.
    private const float DefaultOffsetY = (PinnedTasksLayout.PanelHeight / 2) + (RecipesLayout.PanelHeight / 2) + 12;
    private const long NameRefreshMilliseconds = 1000;

    private readonly Func<string, string> text;
    private readonly RecipeNotes recipes;
    private readonly ClientSettings settings;
    private readonly HudPanel panel;

    // One marks recipes whose ingredients are complete, the other also keeps ticked-off recipes for a moment.
    private readonly CompletionEffects<uint> readyEffects = new();
    private readonly CompletionEffects<uint> completionEffects = new();
    private readonly HudMotion<uint> motion = new();
    private (object? Items, object? Stock, object? WatchedIds) layoutSource;
    private long layoutExpiresAt;
    private RecipesLayout? layout;

    // The recipes that must be laid out again. The mod's fonts can only be measured while texts are written.
    private IReadOnlyList<RecipeHudItem>? itemsToLayOut;
    private readonly RecipesLayout exampleLayout;
    private HudArea area;

    /// <summary>Registers the panel. Must be called while the client mod loads.</summary>
    public RecipesHud(Func<string, string> text, RecipeNotes recipes, ClientSettings settings)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));

        exampleLayout = CreateExampleLayout();
        panel = Hud.Panel("noted-recipes", new HudPanelOptions
        {
            Title = text("recipes.title"),
            Width = PinnedTasksLayout.PanelWidth,
            Height = RecipesLayout.PanelHeight,
            Units = HudPanelUnits.Canvas1080,
            Anchor = HudAnchor.MiddleRight,
            OffsetX = -PinnedTasksHud.DistanceFromScreenEdge,
            OffsetY = DefaultOffsetY,
            PlayHudOnly = true
        });
    }

    /// <summary>Gets whether the panel is shown now.</summary>
    public bool IsVisible => panel.IsVisible;

    /// <summary>Draws the panel for one frame.</summary>
    /// <param name="frame">The current frame.</param>
    /// <param name="canvas">Draws the sheet and collects the texts.</param>
    /// <param name="isPointerShown">Whether recipes can be ticked off now.</param>
    public void Draw(RenderFrameEvent frame, HudCanvas canvas, bool isPointerShown)
    {
        itemsToLayOut = null;
        var items = recipes.Items;
        var watched = completionEffects.WatchedIds;
        var isShown = settings.IsHudEnabled && settings.HudSections.Contains(HudSection.Recipes) && recipes.IsEnabled
            && HudDrawing.IsPlaying(frame.Screen) && !frame.MenuOpen
            && items.Any(item => IsShown(item, watched));
        panel.Visible = isShown;

        if (!frame.Screen.InGame)
        {
            readyEffects.Reset();
            completionEffects.Reset();
            motion.Reset();
        }
        else if (!items.Any(item => IsShown(item, watched)))
        {
            motion.Reset();
        }

        if (panel.IsArranging)
        {
            // An example shows the player where the panel is, even when no recipe is noted.
            if (panel.Scale > 0)
            {
                DrawContents(exampleLayout, frame, canvas, isPointerShown: false, isExample: true);
            }

            return;
        }

        if (!isShown || !panel.IsVisible)
        {
            layout = null;
            return;
        }

        var stock = recipes.Stock;
        var tickCount = Environment.TickCount64;

        // The names are looked up again now and then, because Kiln answers in English until the game's texts are loaded.
        if (layout is null
            || tickCount >= layoutExpiresAt
            || !ReferenceEquals(layoutSource.Items, items)
            || !ReferenceEquals(layoutSource.Stock, stock)
            || !ReferenceEquals(layoutSource.WatchedIds, watched))
        {
            layoutSource = (items, stock, watched);
            layoutExpiresAt = tickCount + NameRefreshMilliseconds;
            itemsToLayOut = items.Where(item => IsShown(item, watched)).Select(item => CreateItem(item, stock)).ToList();
        }

        var shownNow = items.Where(item => IsShown(item, watched)).ToList();
        completionEffects.Update(
            shownNow.Select(item => (item.Recipe.Id, item.IsCompleted)),
            tickCount,
            settings.ShowsHudEffects,
            keepsDone: isPointerShown);

        if (stock is not null)
        {
            readyEffects.Update(
                shownNow.Select(item => (item.Recipe.Id, IsReady(item, stock))),
                tickCount,
                settings.ShowsHudEffects,
                keepsDone: true);
        }

        if (layout is not null)
        {
            motion.Update(
                layout.Rows.Select(row => (row.Item.Id, row.Top)),
                layout.Height,
                tickCount,
                settings.ShowsHudEffects);
            DrawContents(layout, frame, canvas, isPointerShown);
        }
    }

    /// <summary>Prepares changed recipes for the next frame.</summary>
    public void UpdateLayout(UiDraw ui, HudCanvas canvas)
    {
        if (itemsToLayOut is { } items)
        {
            layout = CreateLayout(items, (line, size) => canvas.MeasureWidth(ui, line, size));
            itemsToLayOut = null;
        }
    }

    /// <summary>Provides one invisible click area for each shown recipe on the pointer screen.</summary>
    public void DrawPointerAreas(UiDraw ui)
    {
        if (!panel.IsVisible || layout is not { } shown)
        {
            return;
        }

        var scale = area.Width / PinnedTasksLayout.PanelWidth;

        foreach (var row in shown.Rows)
        {
            ui.SetCursor(area.X, area.Y + ((motion.GetTop(row.Item.Id, row.Top) - (PinnedTasksLayout.RowGap / 2)) * scale));

            if (ui.Button(
                $"##hud-recipe-{row.Item.Id}",
                PinnedTasksLayout.PanelWidth * scale,
                (row.Height + PinnedTasksLayout.RowGap) * scale))
            {
                SetCompleted(row.Item.Id, row.Item.IsOpen);
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        panel.Dispose();
    }

    private static bool IsShown(NotedRecipe item, IReadOnlySet<uint> watchedIds) =>
        item.IsOnHud && (!item.IsCompleted || watchedIds.Contains(item.Recipe.Id));

    private static bool IsReady(NotedRecipe item, IReadOnlyDictionary<uint, int> stock) =>
        item.Recipe.Materials.All(material => MaterialNeed.Create(material, item.Crafts, stock).IsEnough);

    private void SetCompleted(uint recipeId, bool isCompleted)
    {
        Client.Post(() =>
        {
            if (recipes.Apply(store => store.SetCompleted(recipeId, isCompleted)).TextKey is { } error)
            {
                Hud.Toast(text(error), ToastKind.Warning);
            }
        });
    }

    private RecipeHudItem CreateItem(NotedRecipe item, IReadOnlyDictionary<uint, int>? stock) => new(
        item.Recipe.Id,
        recipes.GetName(item),
        item.Crafts,
        !item.IsCompleted,
        [.. item.Recipe.Materials.Select(material =>
        {
            var need = MaterialNeed.Create(material, item.Crafts, stock);
            return new RecipeHudLine(recipes.GetMaterialName(material), need.Text, need.IsEnough, material.IsCountable ? material.Options[0].ItemId : 0);
        })]);

    private static RecipesLayout CreateLayout(IReadOnlyList<RecipeHudItem> items, Func<string, float, float> measure) =>
        RecipesLayout.Create(
            items,
            line => measure(line, PinnedTasksHud.TextSize),
            line => measure(line, IngredientTextSize),
            PinnedTasksLayout.PanelWidth - (2 * PinnedTasksLayout.SidePadding) - PinnedTasksHud.MarksWidth);

    private RecipesLayout CreateExampleLayout()
    {
        RecipeHudItem example = new(0, text("recipes.exampleName"), 2, true,
        [
            new(text("recipes.exampleFirst"), "20 / 16", true),
            new(text("recipes.exampleSecond"), "2 / 8", false)
        ]);

        // The examples are short enough for one line, so they need no measuring.
        return CreateLayout([example], (_, _) => 0);
    }

    private void DrawContents(
        RecipesLayout contents,
        RenderFrameEvent frame,
        HudCanvas canvas,
        bool isPointerShown,
        bool isExample = false)
    {
        area = HudDrawing.GetArea(panel);
        var draw = frame.Draw;
        var height = isExample ? contents.Height : motion.Height;
        var scale = area.Width / PinnedTasksLayout.PanelWidth;
        var sheet = area with { Height = height * scale };

        var tickCount = Environment.TickCount64;
        var left = area.X + (PinnedTasksLayout.SidePadding * scale);
        var textLeft = left + (PinnedTasksHud.MarksWidth * scale);
        var right = area.X + ((PinnedTasksLayout.PanelWidth - PinnedTasksLayout.SidePadding) * scale);

        float LeavingOpacity(RecipeHudItem item) =>
            isPointerShown || isExample ? 1 : completionEffects.GetOpacity(item.Id, !item.IsOpen, tickCount);

        // The sheet disappears together with its last recipe.
        var sheetOpacity = isExample
            ? 1
            : MathF.Min(motion.GetSheetOpacity(tickCount), contents.Rows.Select(row => LeavingOpacity(row.Item)).DefaultIfEmpty(1).Max());
        canvas.DrawSheet(draw, sheet, sheetOpacity);
        canvas.Write(
            left,
            area.Y + (PinnedTasksLayout.Padding * scale),
            text(recipes.TitleKey),
            HudDrawing.Fade(ParchmentStyle.FadedInk, sheetOpacity),
            PinnedTasksHud.HeadingTextSize * scale,
            isHeading: true);

        foreach (var row in contents.Rows)
        {
            var item = row.Item;
            var y = area.Y + ((isExample ? row.Top : motion.GetTop(item.Id, row.Top)) * scale);
            var opacity = LeavingOpacity(item) * (isExample ? 1 : motion.GetOpacity(item.Id, tickCount));

            if ((completionEffects.GetGlowProgress(item.Id, tickCount) ?? readyEffects.GetGlowProgress(item.Id, tickCount)) is { } progress)
            {
                HudDrawing.DrawRowGlow(progress, sheet, y, row.Height, scale, draw);
            }

            // While the pointer is shown, and for a completed recipe, a checkbox replaces the number of crafts.
            if (isPointerShown || !item.IsOpen)
            {
                var boxTop = y + (((PinnedTasksLayout.LineHeight - PinnedTasksHud.CheckboxSize) / 2) * scale);
                PinnedTasksHud.DrawCheckbox(HudDrawing.Fade(ParchmentStyle.FadedInk, opacity), !item.IsOpen, left, boxTop, scale, draw);
            }
            else
            {
                var craftsSize = item.Crafts < 100 ? PinnedTasksHud.TextSize : SmallCraftsTextSize;
                var craftsTop = y + ((PinnedTasksHud.TextSize - craftsSize) / 2 * scale);
                canvas.Write(left, craftsTop, $"{item.Crafts}x", HudDrawing.Fade(ParchmentStyle.FadedInk, opacity), craftsSize * scale);
            }

            var titleColor = HudDrawing.Fade(
                !item.IsOpen ? ParchmentStyle.FadedInk
                : item.IsReady ? ParchmentStyle.EnoughInk
                : ParchmentStyle.Ink,
                opacity);
            canvas.Write(textLeft, y, row.Title, titleColor, PinnedTasksHud.TextSize * scale, isStruck: !item.IsOpen);
            y += PinnedTasksLayout.LineHeight * scale;

            foreach (var line in row.Lines)
            {
                var color = !item.IsOpen
                    ? titleColor
                    : HudDrawing.Fade(line.IsEnough ? ParchmentStyle.EnoughInk : ParchmentStyle.Ink, opacity);
                var size = IngredientTextSize * scale;
                var iconSize = RecipesLayout.IconSize * scale;

                if (line.ItemId != 0 && KilnUi.ItemImage(new ItemId(line.ItemId)) is { } icon)
                {
                    draw.ImageTrimmed(icon, textLeft, y, textLeft + iconSize, y + iconSize, HudDrawing.Fade(new Color(255, 255, 255), opacity));
                }

                canvas.Write(textLeft + iconSize + (RecipesLayout.IconGap * scale), y, line.Name, color, size);
                canvas.Write(right, y, line.Count, color, size, isRightAligned: true);
                y += RecipesLayout.IngredientLineHeight * scale;
            }
        }

        if (contents.HiddenRecipeCount > 0)
        {
            canvas.Write(
                textLeft,
                area.Y + ((height - PinnedTasksLayout.Padding - PinnedTasksLayout.LineHeight) * scale),
                $"+{contents.HiddenRecipeCount} {text("hud.more")}",
                ParchmentStyle.FadedInk,
                PinnedTasksHud.HintTextSize * scale);
        }
    }
}
