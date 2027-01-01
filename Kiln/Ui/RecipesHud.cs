using EmberTasks.Configuration;
using EmberTasks.Core.Crafting;
using EmberTasks.Kiln.Crafting;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Shows the noted and shared recipes and their missing ingredients below the pinned tasks.
/// </summary>
/// <remarks><see cref="PinnedTasksHud"/> owns the panel, the sheet, and the mouse pointer, and calls this class for its part.</remarks>
internal sealed class RecipesHud
{
    private const float IngredientTextSize = 15;
    private const float SmallCraftsTextSize = 13;
    private const long NameRefreshMilliseconds = 1000;

    // More names would leave no space for the common ingredient list below them.
    private const int MaximumNamesAboveList = 6;

    // The common ingredient list is shown like a recipe, so it needs an identifier for its effects and movements.
    private static readonly Guid ListId = new("6f0c2b0e-6a0b-4d8e-9a55-3a1f6c1f7d10");
    private static readonly Guid SharedListId = new("6f0c2b0e-6a0b-4d8e-9a55-3a1f6c1f7d11");

    private readonly Func<string, string> text;
    private readonly RecipeNotes recipes;
    private readonly SharedRecipes sharedRecipes;
    private readonly ClientSettings settings;

    // The first keeps the ingredients of a recipe that became ready for a moment before it folds up to its name. The
    // second keeps a recipe that was ticked off for a moment before it leaves the HUD.
    private readonly CompletionEffects<Guid> readyEffects = new();
    private readonly CompletionEffects<Guid> completionEffects = new();
    private HashSet<Guid> foldedIds = [];
    private readonly HudMotion<Guid> motion = new();
    private (object? Items, object? Stock, object? WatchedIds, object? ReadyIds) layoutSource;
    private (object? Noted, object? Shared, object? HiddenIds, object? Sections, HudIngredients Ingredients) entriesSource;
    private IReadOnlyList<Entry> entries = [];

    // Set when a shared recipe was ticked off here, because the reason for a refusal is otherwise shown only in F8.
    private volatile bool reportsSharedRefusal;
    private long layoutExpiresAt;
    private RecipesLayout? layout;

    // The recipes that must be laid out again. The mod's fonts can only be measured while texts are written.
    private IReadOnlyList<RecipeHudItem>? itemsToLayOut;
    private IReadOnlyList<RecipeHudItem> laidOutItems = [];

    // Whether all recipes disappeared since they were laid out.
    private bool wasEmptied;
    private List<Entry> shownNow = [];
    private RecipesLayout exampleLayout;
    private HudArea area;

    // Changes of the stock and the layout must not fill the log in a long session.
    private const int MaximumLogEntries = 60;
    private readonly Action<string> log;
    private string? lastLogged;
    private int logEntryCount;

    /// <summary>Prepares the recipes' part of the HUD.</summary>
    public RecipesHud(Func<string, string> text, RecipeNotes recipes, SharedRecipes sharedRecipes, ClientSettings settings, Action<string> log)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
        this.sharedRecipes = sharedRecipes ?? throw new ArgumentNullException(nameof(sharedRecipes));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.log = log ?? throw new ArgumentNullException(nameof(log));

        // The examples are measured once the player arranges the HUD.
        exampleLayout = CreateExampleLayout((_, _, _) => 0);
    }

    /// <summary>Gets the height of the recipes, or 0 while there are none.</summary>
    public float Height => layout?.Height ?? 0;

    /// <summary>Gets the height of the example shown while the player arranges the HUD.</summary>
    public float ExampleHeight => exampleLayout.Height;

    /// <summary>Finds the recipes that belong on the HUD now. Returns whether there are any.</summary>
    public bool FindRecipes(GameScreen screen)
    {
        itemsToLayOut = null;
        ReportSharedRefusal();
        var stock = recipes.Stock;
        var watched = completionEffects.WatchedIds;

        // A ready recipe stays, so that the player still sees what the ingredients were gathered for.
        shownNow = GetEntries()
            .Where(item => !item.IsCompleted || watched.Contains(item.Id))
            .ToList();

        LogState(screen, stock);

        if (!screen.InGame)
        {
            readyEffects.Reset();
            completionEffects.Reset();
        }

        if (!screen.InGame || shownNow.Count == 0)
        {
            motion.Reset();
            layout = null;
            wasEmptied |= laidOutItems.Count > 0;
            laidOutItems = [];
        }

        return shownNow.Count > 0;
    }

    /// <summary>Forgets the layout while the HUD is not shown.</summary>
    public void Hide() => layout = null;

    /// <summary>Updates the effects and movements of the recipes found before. Call it only while the HUD is shown.</summary>
    /// <param name="isPointerShown">Whether recipes can be ticked off now.</param>
    public void Update(bool isPointerShown)
    {
        if (shownNow.Count == 0)
        {
            return;
        }

        var items = entries;
        var stock = recipes.Stock;
        var watched = completionEffects.WatchedIds;
        var readyWatched = readyEffects.WatchedIds;
        var tickCount = Environment.TickCount64;

        // The names are looked up again now and then, because Kiln answers in English until the game's texts are loaded.
        if (layout is null
            || tickCount >= layoutExpiresAt
            || !ReferenceEquals(layoutSource.Items, items)
            || !ReferenceEquals(layoutSource.Stock, stock)
            || !ReferenceEquals(layoutSource.WatchedIds, watched)
            || !ReferenceEquals(layoutSource.ReadyIds, readyWatched))
        {
            layoutSource = (items, stock, watched, readyWatched);
            layoutExpiresAt = tickCount + NameRefreshMilliseconds;

            // A recipe that is ticked off keeps its size, so that nothing moves under the mouse pointer.
            var totals = recipes.Totals;
            var showsNamesOnly = settings.HudIngredients == HudIngredients.OneList;
            foldedIds = shownNow
                .Where(item => showsNamesOnly && item.IsRecipe || (item.IsCompleted
                    ? foldedIds.Contains(item.Id)
                    : IsReady(item, stock) && !readyWatched.Contains(item.Id)))
                .Select(item => item.Id)
                .ToHashSet();

            // Folded recipes stand last in their section, so that they do not push out those with missing ingredients.
            itemsToLayOut = shownNow
                .Select(item => CreateItem(item, totals) with { IsFolded = foldedIds.Contains(item.Id) })
                .OrderBy(item => item.IsShared)
                .ThenBy(item => item.IsList)
                .ThenBy(item => item.IsFolded)
                .ToList();
        }

        completionEffects.Update(
            shownNow.Select(item => (item.Id, item.IsCompleted)),
            tickCount,
            settings.ShowsHudEffects,
            keepsDone: isPointerShown);

        // An unknown stock is left out, so that a recipe does not light up only because its stock became known.
        readyEffects.Update(
            shownNow.Where(item => IsStockKnown(item, stock)).Select(item => (item.Id, IsReady(item, stock))),
            tickCount,
            settings.ShowsHudEffects,
            keepsDone: false);

        // Both must be asked every time, because the answer is given only once.
        var (isReady, isCompleted) = (readyEffects.TakeNewGlow(tickCount), completionEffects.TakeNewGlow(tickCount));

        if ((isReady || isCompleted) && settings.PlaysHudSounds)
        {
            HudDrawing.PlayDoneSound();
        }

        if (layout is not null)
        {
            motion.Update(
                layout.Rows.Select(row => (row.Item.Id, row.Top)),
                layout.Height,
                tickCount,
                settings.ShowsHudEffects);
        }
    }

    /// <summary>Draws the recipes, or an example of them, on the common sheet.</summary>
    /// <param name="frame">The current frame.</param>
    /// <param name="canvas">Collects the texts.</param>
    /// <param name="place">Where the recipes begin, and the width of the sheet.</param>
    /// <param name="isPointerShown">Whether recipes can be ticked off now.</param>
    /// <param name="isBelowTasks">Whether tasks stand above the recipes.</param>
    /// <param name="isExample">Whether the example is drawn.</param>
    /// <param name="showsCheckboxes">Whether open recipes get a checkbox, because a pointer is shown.</param>
    /// <param name="selectedId">The entry that a click ticks off, if any.</param>
    public void Draw(RenderFrameEvent frame, HudCanvas canvas, HudArea place, bool isPointerShown, bool isBelowTasks, bool isExample = false, bool showsCheckboxes = false, Guid? selectedId = null)
    {
        if ((isExample ? exampleLayout : layout) is { Rows.Count: > 0 } contents)
        {
            area = place;
            DrawContents(contents, frame, canvas, isPointerShown, isBelowTasks, isExample, showsCheckboxes, selectedId);
        }
    }

    /// <summary>Returns how opaque the most visible recipe is, so that the sheet can disappear with the last one.</summary>
    public float GetLeavingOpacity(bool isPointerShown) => layout is { } shown
        ? shown.Rows.Select(row => GetLeavingOpacity(row.Item, isPointerShown, Environment.TickCount64)).DefaultIfEmpty(1).Max()
        : 0;

    private float GetLeavingOpacity(RecipeHudItem item, bool isPointerShown, long tickCount) =>
        isPointerShown || item.IsOpen ? 1 : completionEffects.GetOpacity(item.Id, isDone: true, tickCount);

    /// <summary>Gets the recipes and ingredient lists that the player can scroll through, in display order.</summary>
    public IEnumerable<Guid> ItemIds => laidOutItems.Select(item => item.Id);

    /// <summary>Takes over changed recipes. Returns whether there are any, so that the HUD must be laid out again.</summary>
    public bool TakeChanges()
    {
        var hasChanged = itemsToLayOut is not null || wasEmptied;
        laidOutItems = itemsToLayOut ?? laidOutItems;
        itemsToLayOut = null;
        wasEmptied = false;
        return hasChanged;
    }

    /// <summary>Creates the overview of the recipes, or null when there are none.</summary>
    /// <param name="ui">Measures the texts.</param>
    /// <param name="canvas">Knows the font of the texts.</param>
    /// <param name="space">The height that the tasks leave for the recipes.</param>
    /// <param name="first">How many recipes the player scrolled past.</param>
    /// <param name="hiddenAbove">How many entries a note above the recipes names. There is none for 0.</param>
    /// <param name="isScrolled">Whether any entry is hidden above. Complete ingredients are then always left out.</param>
    public RecipesLayout? CreateLayout(UiDraw ui, HudCanvas canvas, float space, int first = 0, int hiddenAbove = 0, bool isScrolled = false)
    {
        var remaining = laidOutItems.Skip(first).ToList();

        if (remaining.Count == 0)
        {
            return null;
        }

        var omitted = settings.HudIngredients == HudIngredients.OneList
            ? remaining.Where(item => !item.IsList).GroupBy(item => item.IsShared).SelectMany(group => group.Skip(MaximumNamesAboveList)).ToHashSet()
            : [];
        var created = CreateLayout(
            [.. remaining.Where(item => !omitted.Contains(item))],
            (line, size, isBold) => canvas.MeasureWidth(ui, line, size, isBold),
            omitted.Count > 0 ? space - PinnedTasksLayout.LineHeight : space,
            settings.HudTextScale,
            hiddenAbove,
            isScrolled);

        // The note about hidden recipes is there already when others did not fit either.
        return omitted.Count == 0 ? created : created with
        {
            HiddenRecipeCount = created.HiddenRecipeCount + omitted.Count,
            Height = created.Height + (created.HiddenRecipeCount == 0 ? PinnedTasksLayout.LineHeight : 0)
        };
    }

    /// <summary>Creates the part of the whole list that is shown after scrolling, or null when there are no recipes.</summary>
    /// <param name="ui">Measures the texts.</param>
    /// <param name="canvas">Knows the font of the texts.</param>
    /// <param name="space">The height that the tasks leave on the sheet.</param>
    /// <param name="first">How many recipes the player scrolled past.</param>
    /// <param name="hiddenAbove">How many entries a note above the recipes names. There is none for 0.</param>
    /// <param name="isBelowTasks">Whether tasks stand above the recipes.</param>
    public RecipesLayout? CreateScrolledLayout(UiDraw ui, HudCanvas canvas, float space, int first, int hiddenAbove, bool isBelowTasks) => laidOutItems.Count == 0
        ? null
        : RecipesLayout.CreateScrolled(
            [.. laidOutItems.Skip(first)],
            line => canvas.MeasureWidth(ui, line, PinnedTasksHud.TextSize, isBold: true),
            line => canvas.MeasureWidth(ui, line, IngredientTextSize),
            PinnedTasksLayout.GetTextWidth(settings.HudTextScale),
            space,
            settings.ShowsHudHeadings,
            hiddenAbove,
            isBelowTasks);

    /// <summary>Shows a layout from the next frame on.</summary>
    public void Show(RecipesLayout? created) => layout = created;

    /// <summary>Measures the example again, because the player can change the text size.</summary>
    public void UpdateExample(UiDraw ui, HudCanvas canvas) =>
        exampleLayout = CreateExampleLayout((line, size, isBold) => canvas.MeasureWidth(ui, line, size, isBold));

    /// <summary>Ticks off a shown recipe, or reopens it. Does nothing for an ingredient list or without the permission.</summary>
    public void Toggle(Guid id)
    {
        if (layout?.Rows.FirstOrDefault(row => row.Item.Id == id) is { Item.CanComplete: true } row)
        {
            SetCompleted(row.Item);
        }
    }

    /// <summary>Provides one invisible click area for each shown recipe while a pointer is shown.</summary>
    public void DrawPointerAreas(UiDraw ui, float originX = 0, float originY = 0)
    {
        if (layout is not { } shown)
        {
            return;
        }

        var scale = HudDrawing.GetScale(area, settings.HudTextScale);

        foreach (var row in shown.Rows.Where(row => row.Item.CanComplete))
        {
            ui.SetCursor(
                area.X - originX,
                area.Y - originY + ((motion.GetTop(row.Item.Id, row.Top) - (PinnedTasksLayout.RowGap / 2)) * scale));

            if (ui.Button(
                $"##hud-recipe-{row.Item.Id}",
                area.Width,
                (row.Height + PinnedTasksLayout.RowGap) * scale))
            {
                SetCompleted(row.Item);
            }
        }
    }

    /// <summary>Contains a noted or a shared recipe that belongs on the HUD, or neither for the common ingredient list.</summary>
    /// <param name="List">The ingredients, if this is the list of the recipes that others share.</param>
    private readonly record struct Entry(
        Guid Id,
        bool IsCompleted,
        NotedRecipe? Noted,
        SharedRecipeEntry? Shared,
        IReadOnlyList<(RecipeMaterial Material, MaterialNeed Need)>? List = null)
    {
        /// <summary>Gets whether this is a recipe, not a common ingredient list.</summary>
        public bool IsRecipe => Noted is not null || Shared is not null;
    }

    /// <summary>Returns the recipes of the shown sections. The same list is returned until something changes.</summary>
    private IReadOnlyList<Entry> GetEntries()
    {
        var shared = sharedRecipes.View;
        var source = (recipes.Items, shared, sharedRecipes.HiddenIds, settings.HudSections, settings.HudIngredients);

        if (ReferenceEquals(entriesSource.Noted, source.Items)
            && ReferenceEquals(entriesSource.Shared, shared)
            && ReferenceEquals(entriesSource.HiddenIds, source.HiddenIds)
            && ReferenceEquals(entriesSource.Sections, source.HudSections)
            && entriesSource.Ingredients == source.HudIngredients)
        {
            return entries;
        }

        var showsNoted = source.HudSections.Contains(HudSection.Recipes);
        var noted = showsNoted
            ? source.Items.Where(item => item.IsOnHud)
                .Select(item => new Entry(LocalTasksWindow.CreateRowId(item.Recipe.Id), item.IsCompleted, item, null))
            : [];
        var others = source.HudSections.Contains(HudSection.SharedRecipes)
            ? sharedRecipes.GetOthers(shared, source.Items).Where(item => sharedRecipes.IsOnHud(item.Id))
                .Select(item => new Entry(item.Id, item.IsCompleted, null, item))
                .ToList()
            : [];

        // Below recipes that show their own ingredients, a total helps only from the second one on.
        var recipesForList = source.HudIngredients switch
        {
            HudIngredients.OneList => 1,
            HudIngredients.Both => 2,
            _ => int.MaxValue
        };

        // The list counts recipes without a pin too, so it can stand alone.
        IEnumerable<Entry> list = showsNoted && source.Items.Count(item => !item.IsCompleted && item.Recipe.Materials.Any()) >= recipesForList
            ? [new Entry(ListId, false, null, null)]
            : [];

        // A player cannot remove a recipe of others from a list except by taking it from the HUD, so only those on it count.
        var sharedMaterials = others.Count(item => !item.IsCompleted) >= recipesForList ? SharedMaterialTotals.Create(others.Select(item => item.Shared!)) : [];
        IEnumerable<Entry> sharedList = sharedMaterials.Count > 0 ? [new Entry(SharedListId, false, null, null, sharedMaterials)] : [];
        entries = [.. noted, .. list, .. others, .. sharedList];
        entriesSource = source;
        return entries;
    }

    /// <summary>Writes every change of the numbers that decide what is shown, while runtime diagnostics are on.</summary>
    /// <remarks>It names no recipes, so that a log can be shared.</remarks>
    private void LogState(GameScreen screen, IReadOnlyDictionary<uint, int>? stock)
    {
        if (!settings.LogsRuntimeDiagnostics || !screen.InGame || logEntryCount >= MaximumLogEntries)
        {
            return;
        }

        var noted = recipes.Items;
        var shared = sharedRecipes.GetOthers(sharedRecipes.View, noted).ToList();
        var state = $"recipes {(recipes.IsEnabled ? "on" : "off")}, "
            + $"noted section {(settings.HudSections.Contains(HudSection.Recipes) ? "on" : "off")}, "
            + $"noted {noted.Count} (open {noted.Count(item => !item.IsCompleted)}, open with eye {noted.Count(item => !item.IsCompleted && item.IsOnHud)}), "
            + $"shared section {(settings.HudSections.Contains(HudSection.SharedRecipes) ? "on" : "off")}, "
            + $"shared {shared.Count} (open {shared.Count(item => !item.IsCompleted)}, open with eye {shared.Count(item => !item.IsCompleted && sharedRecipes.IsOnHud(item.Id))}), "
            + $"ready {entries.Count(item => !item.IsCompleted && IsReady(item, stock))}, "
            + $"stock {(stock is null ? "unknown" : "known")}, chests {(recipes.CountsChests ? "counted" : "not counted")}, "
            + $"for the HUD {shownNow.Count}, laid out {layout?.Rows.Count.ToString() ?? "nothing"}";

        if (state != lastLogged)
        {
            lastLogged = state;
            logEntryCount++;
            log($"Recipes on the HUD: {state}.");
        }
    }

    private static bool IsStockKnown(Entry item, IReadOnlyDictionary<uint, int>? stock) =>
        item.List is { } list ? list.Any(material => material.Need.Available is not null)
        : item.Shared is { } shared ? shared.Materials.Any(material => material.Available is not null) : stock is not null;

    private bool IsReady(Entry item, IReadOnlyDictionary<uint, int>? stock) => item.Shared is { } shared
        ? shared.Materials.Any() && shared.Materials.All(material => material.GetNeed(shared.Crafts).IsEnough)
        : item.List is { } list ? list.All(material => material.Need.IsEnough)
        : item.Noted is null ? recipes.Totals.All.All(material => material.Need.IsEnough)
        : item.Noted.Recipe.Materials.Any() && item.Noted.Recipe.Materials.All(material => MaterialNeed.Create(material, item.Noted.Crafts, stock).IsEnough);

    private void ReportSharedRefusal()
    {
        if (reportsSharedRefusal && sharedRecipes.LastError is { } error)
        {
            reportsSharedRefusal = false;
            Hud.Toast(error, ToastKind.Warning);
        }
    }

    private void SetCompleted(RecipeHudItem item)
    {
        var isCompleted = item.IsOpen;

        Client.Post(() =>
        {
            if (item.IsShared)
            {
                sharedRecipes.Change(new(isCompleted ? SharedRecipeAction.Complete : SharedRecipeAction.Reopen, item.Id));
                reportsSharedRefusal = true;
                return;
            }

            // The row's identifier was made from the recipe's, see LocalTasksWindow.CreateRowId.
            var recipeId = BitConverter.ToUInt32(item.Id.ToByteArray());

            reportsSharedRefusal = true;

            if (sharedRecipes.SetCompleted(recipeId, isCompleted).TextKey is { } error)
            {
                Hud.Toast(text(error), ToastKind.Warning);
            }
        });
    }

    private RecipeHudItem CreateItem(Entry entry, MaterialTotals totals) => entry.Shared is { } shared
        ? new RecipeHudItem(
            entry.Id,
            recipes.GetName(shared.RecipeId),
            shared.Crafts,
            !shared.IsCompleted,
            [.. shared.Materials.Select(material => CreateLine(material.ToRecipeMaterial(), material.GetNeed(shared.Crafts)))],
            IsShared: true,
            sharedRecipes.View.CanComplete,
            HasSharedMark: true)
        : entry.List is { } list ? new RecipeHudItem(
            entry.Id,
            text("recipes.ingredients"),
            0,
            IsOpen: true,
            [.. list.Select(item => CreateLine(item.Material, item.Need))],
            IsShared: true,
            CanComplete: false,
            IsList: true,
            HasSharedMark: true)
        : entry.Noted is null ? new RecipeHudItem(
            entry.Id,
            text("recipes.ingredients"),
            0,
            IsOpen: true,
            [.. totals.All.Select(item => CreateLine(item.Material, item.Need))],
            CanComplete: false,
            IsList: true)
        : new RecipeHudItem(
            entry.Id,
            recipes.GetName(entry.Noted.Recipe.Id),
            entry.Noted.Crafts,
            !entry.IsCompleted,
            [.. entry.Noted.Recipe.Materials.Select(material => CreateLine(material, totals.GetNeed(material, entry.Noted.Crafts), showsTotal: settings.HudIngredients != HudIngredients.Both))],
            ShowsShortages: settings.HudIngredients == HudIngredients.PerRecipe,
            HasSharedMark: sharedRecipes.FindShared(entry.Noted) is not null);

    /// <param name="showsTotal">Whether the need of all recipes stands behind the count, because no list below shows it.</param>
    private RecipeHudLine CreateLine(RecipeMaterial material, MaterialNeed need, bool showsTotal = true) =>
        new(recipes.GetMaterialName(material), showsTotal ? need.Text : (need with { NeededByAll = 0 }).Text, need.IsEnough, material.IsCountable ? material.Options[0].ItemId : 0, need.Supply == MaterialSupply.EnoughForOne ? need.MissingForAll : 0);

    private RecipesLayout CreateLayout(IReadOnlyList<RecipeHudItem> items, Func<string, float, bool, float> measure, float space, float textScale, int hiddenAbove = 0, bool hidesComplete = false) =>
        RecipesLayout.Create(
            items,
            line => measure(line, PinnedTasksHud.TextSize, true),
            line => measure(line, IngredientTextSize, false),
            PinnedTasksLayout.GetTextWidth(textScale),
            space,
            settings.ShowsHudHeadings,
            hiddenAbove,
            hidesComplete);

    private RecipesLayout CreateExampleLayout(Func<string, float, bool, float> measure)
    {
        RecipeHudItem example = new(Guid.Empty, text("recipes.exampleName"), 2, true,
        [
            new(text("recipes.exampleFirst"), "20 / 16", true),
            new(text("recipes.exampleSecond"), "2 / 8", false)
        ]);

        return CreateLayout([example], measure, RecipesLayout.SmallestSpace, settings.HudTextScale);
    }

    private void DrawContents(
        RecipesLayout contents,
        RenderFrameEvent frame,
        HudCanvas canvas,
        bool isPointerShown,
        bool isBelowTasks,
        bool isExample,
        bool showsCheckboxes,
        Guid? selectedId)
    {
        var draw = frame.Draw;
        var palette = canvas.Palette;
        var height = isExample ? contents.Height : motion.Height;
        var scale = HudDrawing.GetScale(area, settings.HudTextScale);

        var tickCount = Environment.TickCount64;
        var left = area.X + (PinnedTasksLayout.SidePadding * scale);
        var textLeft = left + (PinnedTasksHud.MarksWidth * scale);
        var right = area.X + area.Width - (PinnedTasksLayout.SidePadding * scale);

        float LeavingOpacity(RecipeHudItem item) => isExample ? 1 : GetLeavingOpacity(item, isPointerShown, tickCount);

        // The heading appears with the first recipe and disappears with the last one.
        var headingOpacity = isExample
            ? 1
            : MathF.Min(motion.GetSheetOpacity(tickCount), GetLeavingOpacity(isPointerShown));

        var top = area.Y + (PinnedTasksLayout.Padding * scale);

        if (contents.HiddenAbove > 0)
        {
            canvas.Write(textLeft, top, $"+{contents.HiddenAbove} {text("hud.more")}", HudDrawing.Fade(palette.FadedInk, headingOpacity), PinnedTasksHud.HintTextSize * scale);
            top += PinnedTasksLayout.LineHeight * scale;
        }

        if (settings.ShowsHudHeadings)
        {
            canvas.Write(
                left,
                top,
                text(contents.Rows.Count > 0 && contents.Rows[0].Item.IsShared ? "recipes.sharedTitle" : recipes.TitleKey),
                HudDrawing.Fade(palette.FadedInk, headingOpacity),
                PinnedTasksHud.HeadingTextSize * scale,
                isBold: true);
        }
        else if (isBelowTasks)
        {
            canvas.DrawSeparator(draw, area, area.Y + ((PinnedTasksLayout.Padding - PinnedTasksLayout.SeparatorDistance) * scale), scale, headingOpacity);
        }

        foreach (var row in contents.Rows)
        {
            var item = row.Item;
            var y = area.Y + ((isExample ? row.Top : motion.GetTop(item.Id, row.Top)) * scale);
            var opacity = LeavingOpacity(item) * (isExample ? 1 : motion.GetOpacity(item.Id, tickCount));

            if (row.HasHeading && !settings.ShowsHudHeadings)
            {
                canvas.DrawSeparator(draw, area, y - (PinnedTasksLayout.SeparatorDistance * scale), scale, opacity);
            }
            else if (row.HasHeading)
            {
                canvas.Write(
                    left,
                    y - (PinnedTasksLayout.ScopeHeadingHeight * scale),
                    text("recipes.sharedTitle"),
                    HudDrawing.Fade(palette.FadedInk, opacity),
                    PinnedTasksHud.HeadingTextSize * scale,
                    isBold: true);
            }

            if (selectedId == item.Id)
            {
                HudDrawing.DrawSelection(area, y, row.Height, scale, palette.Hover, draw);
            }

            if (item.IsOpen && readyEffects.GetGlowProgress(item.Id, tickCount) is { } readyProgress)
            {
                HudDrawing.DrawFlash(readyProgress, area, y, row.Height, scale, canvas.FlashOpacity, draw);
            }
            else if (completionEffects.GetGlowProgress(item.Id, tickCount) is { } progress)
            {
                HudDrawing.DrawFlash(progress, area, y, row.Height, scale, canvas.FlashOpacity, draw);
            }

            // While a pointer can tick off recipes, and for a completed one, a checkbox replaces the number of crafts.
            if ((showsCheckboxes && item.CanComplete) || !item.IsOpen)
            {
                var boxTop = y + (((PinnedTasksLayout.LineHeight - PinnedTasksHud.CheckboxSize) / 2) * scale);
                PinnedTasksHud.DrawCheckbox(HudDrawing.Fade(palette.FadedInk, opacity * canvas.Opacity), !item.IsOpen, left, boxTop, scale, draw, palette, canvas.OutlineStrength);
            }
            else if (!item.IsList)
            {
                var craftsSize = item.Crafts < 100 ? PinnedTasksHud.TextSize : SmallCraftsTextSize;
                var craftsTop = y + ((PinnedTasksHud.TextSize - craftsSize) / 2 * scale);
                canvas.Write(left, craftsTop, $"{item.Crafts}x", HudDrawing.Fade(palette.FadedInk, opacity), craftsSize * scale, isBold: true);
            }

            var titleColor = HudDrawing.Fade(
                !item.IsOpen || (item.IsList && !item.IsReady) ? palette.FadedInk : palette.GetSupply(item.Supply),
                opacity);
            canvas.Write(textLeft, y, row.Title, titleColor, PinnedTasksHud.TextSize * scale, isBold: true, isStruck: !item.IsOpen);

            var titleRight = right;

            if (item.HasSharedMark)
            {
                canvas.DrawPeople(draw, right, y, scale, opacity);
                titleRight -= PinnedTasksLayout.SharedMarkWidth * scale;
            }

            if (row.HiddenLineCount > 0 && item.IsOpen)
            {
                canvas.Write(
                    titleRight,
                    y,
                    $"+{row.HiddenLineCount}",
                    HudDrawing.Fade(palette.FadedInk, opacity),
                    IngredientTextSize * scale,
                    isRightAligned: true);
            }

            foreach (var shortage in row.Shortages ?? [])
            {
                var end = titleRight - (shortage.Right * scale);
                canvas.Write(end, y, shortage.Text, titleColor, IngredientTextSize * scale, isRightAligned: true);

                if (shortage.ItemId != 0 && KilnUi.ItemImage(new ItemId(shortage.ItemId)) is { } icon)
                {
                    var iconRight = end - ((shortage.TextWidth + RecipesLayout.IconGap) * scale);
                    var iconSize = RecipesLayout.IconSize * scale;
                    canvas.DrawIcon(draw, icon, iconRight - iconSize, y, iconSize, opacity);
                }
            }

            y += PinnedTasksLayout.LineHeight * scale;

            // The ingredients of a ready recipe fade out before it folds up to its name.
            var lineOpacity = isExample || !item.IsOpen ? opacity : opacity * readyEffects.GetOpacity(item.Id, item.IsReady, tickCount);

            foreach (var line in row.Lines)
            {
                var color = !item.IsOpen
                    ? titleColor
                    : HudDrawing.Fade(palette.GetSupply(line.Supply), lineOpacity);
                var size = IngredientTextSize * scale;
                var iconSize = RecipesLayout.IconSize * scale;

                if (line.ItemId != 0 && KilnUi.ItemImage(new ItemId(line.ItemId)) is { } icon)
                {
                    canvas.DrawIcon(draw, icon, textLeft, y, iconSize, lineOpacity);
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
                palette.FadedInk,
                PinnedTasksHud.HintTextSize * scale);
        }
    }
}
