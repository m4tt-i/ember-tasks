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

    // Below the tallest pinned-task panel, which is centred vertically at the same screen edge.
    private const float DefaultOffsetY = (PinnedTasksLayout.PanelHeight / 2) + (RecipesLayout.PanelHeight / 2) + 12;
    private const long NameRefreshMilliseconds = 1000;
    private static readonly Color EnoughColor = new(140, 200, 120);

    private readonly Func<string, string> text;
    private readonly RecipeNotes recipes;
    private readonly ClientSettings settings;
    private readonly HudPanel panel;

    // One marks recipes whose ingredients are complete, the other also keeps ticked-off recipes for a moment.
    private readonly CompletionEffects<uint> readyEffects = new();
    private readonly CompletionEffects<uint> completionEffects = new();
    private (object? Items, object? Stock, object? WatchedIds, float Scale) layoutSource;
    private long layoutExpiresAt;
    private RecipesLayout? layout;

    /// <summary>Registers the panel. Must be called while the client mod loads.</summary>
    public RecipesHud(Func<string, string> text, RecipeNotes recipes, ClientSettings settings)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));

        panel = Hud.Panel("noted-recipes", new HudPanelOptions
        {
            Title = text("recipes.title"),
            Width = PinnedTasksLayout.PanelWidth,
            Height = RecipesLayout.PanelHeight,
            Units = HudPanelUnits.Canvas1080,
            Anchor = HudAnchor.MiddleRight,
            OffsetX = -PinnedTasksHud.DistanceFromScreenEdge,
            OffsetY = DefaultOffsetY,
            PlayHudOnly = true,
            Preview = DrawPreview
        });
    }

    /// <summary>Gets whether the panel is shown now.</summary>
    public bool IsVisible => panel.IsVisible;

    /// <summary>Draws the panel for one frame.</summary>
    public void Draw(RenderFrameEvent frame, bool isPointerShown)
    {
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
        }

        if (!isShown || !panel.IsVisible)
        {
            return;
        }

        var scale = panel.Scale;
        var draw = frame.Draw;
        var stock = recipes.Stock;
        var tickCount = Environment.TickCount64;

        // The names are looked up again now and then, because Kiln answers in English until the game's texts are loaded.
        if (layout is null
            || tickCount >= layoutExpiresAt
            || !ReferenceEquals(layoutSource.Items, items)
            || !ReferenceEquals(layoutSource.Stock, stock)
            || !ReferenceEquals(layoutSource.WatchedIds, watched)
            || layoutSource.Scale != scale)
        {
            layoutSource = (items, stock, watched, scale);
            layoutExpiresAt = tickCount + NameRefreshMilliseconds;
            var shownItems = items.Where(item => IsShown(item, watched)).Select(item => CreateItem(item, stock)).ToList();
            layout = CreateLayout(shownItems, (line, size) => draw.MeasureText(line, size * scale).Width / scale);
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

        DrawContents(
            layout,
            isPointerShown,
            (x0, y0, x1, y1, color, rounding) => draw.FillRect(x0, y0, x1, y1, color, rounding),
            (x, y, line, color, size) => draw.Text(x, y, line, color, size),
            (line, size) => draw.MeasureText(line, size).Width,
            (itemId, x, y, size) =>
            {
                if (KilnUi.ItemImage(new ItemId(itemId)) is { } icon)
                {
                    draw.ImageTrimmed(icon, x, y, x + size, y + size);
                }
            });
    }

    /// <summary>Provides one invisible click area for each shown recipe on the pointer screen.</summary>
    public void DrawPointerAreas(UiDraw ui)
    {
        if (!panel.IsVisible || layout is not { } shown)
        {
            return;
        }

        var rect = panel.Rect;
        var scale = panel.Scale;

        foreach (var row in shown.Rows)
        {
            ui.SetCursor(rect.X, rect.Y + ((row.Top - (PinnedTasksLayout.RowGap / 2)) * scale));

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
            PinnedTasksLayout.PanelWidth - (2 * PinnedTasksLayout.Padding) - PinnedTasksHud.MarksWidth);

    /// <summary>Draws an example while the player arranges the HUD, even when no recipe is noted.</summary>
    private void DrawPreview(UiDraw ui)
    {
        RecipeHudItem example = new(0, text("recipes.exampleName"), 2, true,
        [
            new(text("recipes.exampleFirst"), "20 / 16", true),
            new(text("recipes.exampleSecond"), "2 / 8", false)
        ]);

        DrawContents(
            CreateLayout([example], (line, size) => ui.MeasureText(line).Width * size / ui.Cursor.FontSize),
            isPointerShown: false,
            (x0, y0, x1, y1, color, rounding) => ui.DrawRect(UiLayer.Background, x0, y0, x1, y1, color, rounding),
            (x, y, line, color, size) => ui.DrawText(UiLayer.Background, x, y, line, color, size),
            (line, size) => ui.MeasureText(line).Width * size / ui.Cursor.FontSize);
    }

    private void DrawContents(
        RecipesLayout contents,
        bool isPointerShown,
        Action<float, float, float, float, Color, float> fillRect,
        Action<float, float, string, Color, float> drawText,
        Func<string, float, float> measureWidth,
        Action<uint, float, float, float>? drawIcon = null)
    {
        var rect = panel.Rect;
        var scale = panel.Scale;
        var tickCount = Environment.TickCount64;
        var left = rect.X + (PinnedTasksLayout.Padding * scale);
        var textLeft = left + (PinnedTasksHud.MarksWidth * scale);
        var right = rect.X + ((PinnedTasksLayout.PanelWidth - PinnedTasksLayout.Padding) * scale);

        fillRect(
            rect.X,
            rect.Y,
            rect.X + (PinnedTasksLayout.PanelWidth * scale),
            rect.Y + (contents.Height * scale),
            PinnedTasksHud.BackgroundColor,
            6 * scale);
        drawText(
            left,
            rect.Y + (PinnedTasksLayout.Padding * scale),
            text("recipes.title"),
            PinnedTasksHud.HeadingColor,
            PinnedTasksHud.HeadingTextSize * scale);

        foreach (var row in contents.Rows)
        {
            var item = row.Item;
            var y = rect.Y + (row.Top * scale);
            var titleSize = PinnedTasksHud.TextSize * scale;
            var opacity = isPointerShown ? 1 : completionEffects.GetOpacity(item.Id, tickCount);

            if ((completionEffects.GetGlowProgress(item.Id, tickCount) ?? readyEffects.GetGlowProgress(item.Id, tickCount)) is { } progress)
            {
                HudDrawing.DrawGlow(
                    progress,
                    rect.X,
                    y - (PinnedTasksLayout.RowGap / 2 * scale),
                    rect.X + (PinnedTasksLayout.PanelWidth * scale),
                    y + ((row.Height + (PinnedTasksLayout.RowGap / 2)) * scale),
                    scale,
                    fillRect);
            }

            // While the pointer is shown, and for a completed recipe, a checkbox replaces the number of crafts.
            if (isPointerShown || !item.IsOpen)
            {
                var boxTop = y + (((PinnedTasksLayout.LineHeight - PinnedTasksHud.CheckboxSize) / 2) * scale);
                PinnedTasksHud.DrawCheckbox(HudDrawing.Fade(PinnedTasksHud.HeadingColor, opacity), !item.IsOpen, left, boxTop, scale, fillRect);
            }
            else
            {
                var craftsSize = item.Crafts < 100 ? PinnedTasksHud.TextSize : SmallCraftsTextSize;
                var craftsTop = y + ((PinnedTasksHud.TextSize - craftsSize) / 2 * scale);
                drawText(left, craftsTop, $"{item.Crafts}x", PinnedTasksHud.HeadingColor, craftsSize * scale);
            }

            var titleColor = HudDrawing.Fade(
                !item.IsOpen ? PinnedTasksHud.CompletedColor
                : item.IsReady ? EnoughColor
                : PinnedTasksHud.TextColor,
                opacity);
            drawText(textLeft, y, row.Title, titleColor, titleSize);

            if (!item.IsOpen)
            {
                var strikeTop = y + (0.55f * titleSize);
                fillRect(
                    textLeft,
                    strikeTop,
                    textLeft + measureWidth(row.Title, titleSize),
                    strikeTop + MathF.Max(1, 1.5f * scale),
                    titleColor,
                    0);
            }

            y += PinnedTasksLayout.LineHeight * scale;

            foreach (var line in row.Lines)
            {
                var color = !item.IsOpen ? titleColor : line.IsEnough ? EnoughColor : PinnedTasksHud.TextColor;
                var size = IngredientTextSize * scale;

                if (line.ItemId != 0)
                {
                    drawIcon?.Invoke(line.ItemId, textLeft, y, RecipesLayout.IconSize * scale);
                }

                drawText(textLeft + ((RecipesLayout.IconSize + RecipesLayout.IconGap) * scale), y, line.Name, color, size);
                drawText(right - measureWidth(line.Count, size), y, line.Count, color, size);
                y += RecipesLayout.IngredientLineHeight * scale;
            }
        }

        if (contents.HiddenRecipeCount > 0)
        {
            drawText(
                textLeft,
                rect.Y + ((contents.Height - PinnedTasksLayout.Padding - PinnedTasksLayout.LineHeight) * scale),
                $"+{contents.HiddenRecipeCount} {text("hud.more")}",
                PinnedTasksHud.HintColor,
                PinnedTasksHud.HintTextSize * scale);
        }
    }
}
