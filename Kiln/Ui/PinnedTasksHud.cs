using EmberTasks.Configuration;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Runtime;
using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Shows the open pinned tasks while playing, and the recipes below them on the same sheet.
/// </summary>
/// <remarks>
/// Kiln owns the position, size, and visibility chosen by the player on its own HUD page. This class only supplies the
/// default placement and draws inside the panel.
/// The HUD key does what the player chose in the settings: an invisible full-screen Kiln screen takes the mouse and shows a
/// pointer, or <see cref="HudSelectionInput"/> receives the mouse without one. In the package for Kiln 1.0, HudMouseWindow
/// also lets the player click the HUD with Kiln's shared key. The screen and that window only contain the click areas; the
/// panel itself is always drawn in the same place by <see cref="Draw"/>.
/// </remarks>
internal sealed class PinnedTasksHud : IDisposable
{
    internal const float HeadingTextSize = 17;
    internal const float TextSize = 17;
    internal const float HintTextSize = 14;
    private const float MarkSize = 6;
    private const float MarkStep = 8;
    internal const float MarksWidth = 32;
    internal const float DistanceFromScreenEdge = 24;
    internal const float CheckboxSize = 15;
    private const float OutlineWidth = 1;
    private const long LayoutRefreshMilliseconds = 1000;
    private const long AnswerTimeoutMilliseconds = 2000;

    // Kiln's codes for one notch of the mouse wheel.
    private const uint WheelUp = 0x100;
    private const uint WheelDown = 0x101;

    private readonly Func<string, string> text;
    private readonly LocalTasksWindow tasksWindow;
    private readonly ClientSettings settings;
    private readonly RecipesHud recipesHud;
    private readonly HudPanel panel;
    private readonly HudSelectionInput selectionInput;

    // Which one the package contains depends on the Kiln version it is made for, see Directory.Build.props.
    private readonly UiTheme pointerTheme;
    private readonly UiScreen pointerScreen;
    private readonly KeyListener mouseListener;
    private volatile bool pointerWasSeen;

#if KILN_1
    private readonly HudMouseWindow hudMouse;

    // Kiln's shared key also shows the panels of other mods, which may use the wheel themselves.
    private volatile bool isSharedPointerOnHud;
#endif

    // Clicks whose result has not arrived yet, with the state they ask for. Used on the render thread only.
    private readonly Dictionary<Guid, (bool IsOpen, long ExpiresAt)> requestedStates = [];
    private long reportErrorsUntil;

    // Lets completed tasks light up and stay for a moment, or until the HUD key is released.
    private readonly CompletionEffects<Guid> effects = new();

    // Moves the rows and the headings. A heading has a list and no task.
    private readonly HudMotion<(PinnedTaskScope? Heading, Guid Task)> motion = new();

    // Moves the recipes when the tasks above them change, and the lower edge of the sheet. Its only entry is the recipes.
    private readonly HudMotion<int> dockMotion = new();
    private readonly GameHudWatcher gameHud;
    private readonly HudFade fade = new();
    private readonly HudScroll scroll = new();
    private readonly HudCanvas canvas;
    private PinnedTasksLayout exampleLayout;
    private IReadOnlyList<PinnedTask>? layoutTasks;
    private long layoutExpiresAt;
    private float layoutTextScale;
    private PinnedTasksLayout? layout;

    // The tasks whose titles must be wrapped again. The mod's fonts can only be measured while texts are written.
    private IReadOnlyList<PinnedTask>? tasksToLayOut;

    // Whether the last task disappeared, so that the recipes get its space.
    private bool wasEmptied;
    private bool isPointerShownNow;

    // Whether the whole list replaces the overview while entries can be ticked off, and for which state it was laid out.
    private bool isListOpen;
    private bool wasPointerShown;

    // The height that the sheet keeps while it shows the whole list, or 0 for the overview.
    private float scrolledHeight;
    private HudArea area;

    // The part of the panel that is really covered by the sheet in this frame.
    private HudArea sheetArea;

    /// <summary>Registers the panel. Must be called while the client mod loads.</summary>
    /// <param name="text">Returns localized text.</param>
    /// <param name="tasksWindow">Supplies the pinned tasks and changes them.</param>
    /// <param name="recipesHud">Draws the noted recipes and shares the mouse pointer.</param>
    /// <param name="settings">Contains what the player wants to see.</param>
    /// <param name="log">Writes to the mod's log.</param>
    public PinnedTasksHud(
        Func<string, string> text,
        LocalTasksWindow tasksWindow,
        RecipesHud recipesHud,
        ClientSettings settings,
        Action<string> log)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.tasksWindow = tasksWindow ?? throw new ArgumentNullException(nameof(tasksWindow));
        this.recipesHud = recipesHud ?? throw new ArgumentNullException(nameof(recipesHud));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));

        gameHud = new GameHudWatcher(log ?? throw new ArgumentNullException(nameof(log)), () => settings.LogsRuntimeDiagnostics);
        canvas = new HudCanvas(tasksWindow.Parchment, settings);
        exampleLayout = CreateExampleLayout(_ => true);

        panel = Hud.Panel("pinned-tasks", new HudPanelOptions
        {
            Title = text("hud.title"),
            Width = PinnedTasksLayout.PanelWidth,
            Height = HudDock.PanelHeight,
            Units = HudPanelUnits.Canvas1080,
            Anchor = HudAnchor.MiddleRight,
            PivotY = HudDock.PivotY,
            OffsetX = -DistanceFromScreenEdge,
            PlayHudOnly = true
        });

        selectionInput = new HudSelectionInput(scroll.Move, log);
        pointerTheme = KilnUi.Themes.Define("hud-pointer", CreatePointerThemeSpec());
        pointerScreen = KilnUi.Screen(text("hud.title"), DrawPointerScreen, new UiScreenOptions
        {
            FullScreen = true,
            DimBackground = false,
            TitleBar = false,
            CloseButton = false,
            Theme = pointerTheme
        });

#if KILN_1
        hudMouse = new HudMouseWindow(text("hud.title"), pointerTheme, (ui, window) =>
        {
            isSharedPointerOnHud = ui.Pointer is { } pointer
                && pointer.X >= window.X && pointer.X < window.X + window.Width
                && pointer.Y >= window.Y && pointer.Y < window.Y + window.Height;
            DrawClickAreas(ui, window.X, window.Y);
        });
#endif

        mouseListener = KeyInput.Listen(OnMouseInput);

        if (!mouseListener.Ok)
        {
            log($"The mouse wheel cannot scroll the HUD while a pointer is shown: {mouseListener.Reason}.");
        }

        KilnUi.Frame += WriteTexts;
    }

    /// <summary>Gets whether the wheel belongs to the HUD because a pointer is shown for it. Any thread.</summary>
#if KILN_1
    private bool IsPointerOnHud => pointerScreen.IsOpen || (hudMouse.IsActive && isSharedPointerOnHud);
#else
    private bool IsPointerOnHud => pointerScreen.IsOpen;
#endif

    /// <summary>
    /// Lets the player tick off entries until <see cref="EndControl"/>, with a pointer or by moving the mouse, as chosen in the
    /// settings. Does nothing while the panel is not visible. Any thread.
    /// </summary>
    /// <remarks>With a pointer, Kiln takes the mouse and keyboard. A running character keeps running.</remarks>
    public void BeginControl()
    {
        // The task window already shows the pointer and has its own checkboxes.
        if (!panel.IsVisible || tasksWindow.IsOpenOnScreen || pointerScreen.IsOpen)
        {
            return;
        }

#if KILN_1
        // The pointer of Kiln's shared key needs the buttons itself.
        if (hudMouse.IsActive)
        {
            return;
        }
#endif

        if (settings.HudControl == HudControl.MouseMovement)
        {
            selectionInput.Begin();
        }
        else if (!selectionInput.IsActive)
        {
            pointerWasSeen = false;
            pointerScreen.Open();
        }
    }

    /// <summary>Gives the mouse back to the game. Any thread.</summary>
    public void EndControl()
    {
        selectionInput.End();
        pointerScreen.Close();
    }

    /// <summary>Gives the mouse back if the release of the HUD key was lost. The pointer notices that itself.</summary>
    public void EndSelection() => selectionInput.End();

    /// <summary>Draws the panel for one frame.</summary>
    public void Draw(RenderFrameEvent frame)
    {
#if KILN_1
        DrawPanel(frame, hudMouse.IsActive || pointerScreen.IsOpen || selectionInput.IsActive);
        PlaceHudMouse();
#else
        DrawPanel(frame, pointerScreen.IsOpen || selectionInput.IsActive);
#endif

        // Without a visible HUD, the wheel and the buttons would be taken from the game for nothing.
        if (selectionInput.IsActive && (!panel.Visible || !panel.IsVisible || tasksWindow.IsOpenOnScreen))
        {
            selectionInput.End();
        }

        // Kiln ends the selection itself when a menu opens.
        selectionInput.CleanUpIfEnded();
        selectionInput.FollowCamera(frame.Camera);
    }

#if KILN_1
    /// <summary>Offers the HUD to Kiln's shared key while it is shown, and only then.</summary>
    private void PlaceHudMouse()
    {
        // Kiln draws a hint with its key beside every panel that takes part, which a mod cannot change. So Ember Tasks takes part
        // only if the player wants that, and not beside mouse movement, which is meant to work without a pointer.
        // The task window has its own checkboxes. Leaving Kiln's shared key also ends it if LS+RS, which opens the task
        // window, has started it at the same time.
        var isShown = settings.UsesSharedHudKey && settings.HudControl == HudControl.Pointer
            && panel.Visible && panel.IsVisible && !panel.IsArranging && !tasksWindow.IsOpenOnScreen && !pointerScreen.IsOpen
            && !selectionInput.IsActive && sheetArea is { Width: > 0, Height: > 0 };

        if (isShown)
        {
            hudMouse.Show(sheetArea);
        }
        else
        {
            hudMouse.Hide();
        }
    }
#endif

    private void DrawPanel(RenderFrameEvent frame, bool isPointerShown)
    {
        sheetArea = default;
        canvas.Clear();
        tasksToLayOut = null;
        isPointerShownNow = isPointerShown;
        gameHud.Update(frame.Screen);

        if (frame.Screen.InGame)
        {
            fade.Update(gameHud.IsShown, Environment.TickCount64, settings.ShowsHudEffects);
        }
        else
        {
            fade.Reset();
        }

        var tasks = settings.IsHudEnabled && frame.Screen.InGame ? tasksWindow.GetPinnedTasks(effects.WatchedIds) : [];
        var hasRecipes = recipesHud.FindRecipes(frame.Screen) && settings.IsHudEnabled;
        ReportRefusedChange();
        UpdateRequestedStates(tasks, isPointerShown);

        // The panel stays visible beside the F8 window, so that pinning a task shows its effect at once.
        panel.Visible = (tasks.Count > 0 || hasRecipes)
            && !frame.MenuOpen && HudDrawing.IsPlaying(frame.Screen) && fade.Opacity > 0;
        canvas.Opacity = panel.IsArranging ? 1 : fade.Opacity;

        if (!frame.Screen.InGame)
        {
            effects.Reset();
            scroll.Reset();
        }

        if (tasks.Count == 0)
        {
            motion.Reset();
            layout = null;
            wasEmptied |= layoutTasks is { Count: > 0 };
            layoutTasks = [];

            if (!hasRecipes)
            {
                dockMotion.Reset();
            }
        }

        if (panel.IsArranging)
        {
            scroll.Suspend();

            // Examples show the player where the panel is, even when nothing is pinned.
            if (panel.Scale > 0)
            {
                DrawExample(frame);
            }

            return;
        }

        if (!panel.Visible || !panel.IsVisible)
        {
            layout = null;
            layoutTasks = null;
            recipesHud.Hide();
            scroll.Suspend();
            return;
        }

        UpdateTasks(tasks, isPointerShown);
        recipesHud.Update(isPointerShown);
        DrawSheet(frame, isPointerShown);
    }

    private void UpdateTasks(IReadOnlyList<PinnedTask> tasks, bool isPointerShown)
    {
        if (tasks.Count == 0)
        {
            return;
        }

        var tickCount = Environment.TickCount64;
        effects.Update(
            tasks.Select(task => (task.Id, !task.IsOpen)),
            tickCount,
            settings.ShowsHudEffects,
            keepsDone: isPointerShown);

        if (effects.TakeNewGlow(tickCount) && settings.PlaysHudSounds)
        {
            HudDrawing.PlayDoneSound();
        }

        // The regular refresh also replaces a layout that was measured before Kiln had loaded the font.
        if (!ReferenceEquals(layoutTasks, tasks) || layoutTextScale != settings.HudTextScale || tickCount >= layoutExpiresAt)
        {
            tasksToLayOut = tasks;
        }

        if (layout is not null)
        {
            motion.Update(
                layout.Headings.Select(heading => (GetMotionId(heading), heading.Top))
                    .Concat(layout.Rows.Select(row => (((PinnedTaskScope?)null, row.Task.Id), row.Top))),
                layout.Height,
                tickCount,
                settings.ShowsHudEffects);
        }
    }

    /// <summary>Gets whether entries get checkboxes now. Without a pointer, there is nothing to aim at: the highlight is enough.</summary>
    private bool ShowsCheckboxes => isPointerShownNow && !selectionInput.IsActive;

    /// <summary>Draws the common sheet, the tasks on it, and the recipes below them.</summary>
    private void DrawSheet(RenderFrameEvent frame, bool isPointerShown)
    {
        var dock = HudDock.Create(layout?.Height ?? 0, recipesHud.Height, settings.ShowsHudHeadings);

        // Nothing was measured yet. This takes one frame.
        if (dock.Height <= 0)
        {
            return;
        }

        var tickCount = Environment.TickCount64;
        dockMotion.Update([(0, dock.RecipesTop)], MathF.Max(dock.Height, scrolledHeight), tickCount, settings.ShowsHudEffects);
        area = HudDrawing.GetArea(panel);
        var scale = HudDrawing.GetScale(area, settings.HudTextScale);

        // The sheet disappears together with its last entry, but not while others are only hidden.
        var opacity = MathF.Min(
            dockMotion.GetSheetOpacity(tickCount),
            scroll.HidesEntries ? 1 : MathF.Max(
                layout is null ? 0 : GetLeavingOpacity(layout.Rows, isPointerShown, tickCount),
                recipesHud.GetLeavingOpacity(isPointerShown)));
        sheetArea = area with { Height = dockMotion.Height * scale };
        canvas.DrawSheet(frame.Draw, sheetArea, opacity);

        if (layout is not null)
        {
            DrawTasks(layout, frame, isPointerShown);
        }

        var recipesTop = dockMotion.GetTop(0, dock.RecipesTop);
        recipesHud.Draw(frame, canvas, area with { Y = area.Y + (recipesTop * scale) }, isPointerShown, isBelowTasks: layout is not null, showsCheckboxes: ShowsCheckboxes, selectedId: scroll.SelectedId);
    }

    private void DrawExample(RenderFrameEvent frame)
    {
        var dock = HudDock.Create(exampleLayout.Height, recipesHud.ExampleHeight, settings.ShowsHudHeadings);
        area = HudDrawing.GetArea(panel);
        var scale = HudDrawing.GetScale(area, settings.HudTextScale);
        canvas.DrawSheet(frame.Draw, area with { Height = dock.Height * scale }, 1);
        DrawTasks(exampleLayout, frame, isPointerShown: false, isExample: true);
        recipesHud.Draw(frame, canvas, area with { Y = area.Y + (dock.RecipesTop * scale) }, isPointerShown: false, isBelowTasks: true, isExample: true);
    }

    private float GetLeavingOpacity(IEnumerable<PinnedTaskRow> rows, bool isPointerShown, long tickCount) => isPointerShown
        ? 1
        : rows.Select(row => effects.GetOpacity(row.Task.Id, !row.Task.IsOpen, tickCount)).DefaultIfEmpty(1).Max();

    /// <summary>Writes the texts of the tasks and recipes, then prepares changed contents for the next frame.</summary>
    private void WriteTexts(UiDraw ui)
    {
        canvas.Flush(ui);
        var isSelecting = selectionInput.IsActive;

        if (!isSelecting)
        {
            scroll.ClearSelection();
        }

        UpdateLayout(ui, isSelecting);

        // After the wheel was applied, so that a click hits the entry that was selected last.
        if (selectionInput.TakeClick() && isSelecting && scroll.SelectedId is { } id)
        {
            ToggleEntry(id);
        }
    }

    private void UpdateLayout(UiDraw ui, bool isSelecting)
    {
        var textScale = settings.HudTextScale;
        var titleWidth = PinnedTasksLayout.GetTextWidth(textScale);
        bool Fits(string line) => canvas.MeasureWidth(ui, line, TextSize) <= titleWidth;
        bool FitsBesidePeople(string line) => canvas.MeasureWidth(ui, line, TextSize) <= titleWidth - PinnedTasksLayout.SharedMarkWidth;

        if (panel.IsArranging)
        {
            exampleLayout = CreateExampleLayout(Fits, FitsBesidePeople);
            recipesHud.UpdateExample(ui, canvas);
        }

        var hasChanged = recipesHud.TakeChanges() || wasEmptied || scroll.HasRequest || (isSelecting && scroll.SelectedId is null)
            || isPointerShownNow != wasPointerShown;
        wasEmptied = false;

        if (tasksToLayOut is not null)
        {
            layoutTasks = tasksToLayOut;
            layoutTextScale = textScale;
            layoutExpiresAt = Environment.TickCount64 + LayoutRefreshMilliseconds;
            tasksToLayOut = null;
            hasChanged = true;
        }

        // Without tasks that were found in this frame, the HUD is hidden.
        if (!hasChanged || layoutTasks is not { } tasks)
        {
            return;
        }

        // While playing, an overview shows the most important entries of both parts. Tasks and recipes become one long list, in
        // which every entry keeps its form, as soon as the player can scroll, and not with the first step: otherwise, tasks
        // that the overview left out would push the recipes down while the player scrolls down. The sheet keeps its height.
        var overviewTasks = tasks.Count > 0 ? PinnedTasksLayout.Create(tasks, Fits, settings.ShowsHudHeadings, FitsBesidePeople) : null;
        var overviewRecipes = recipesHud.CreateLayout(ui, canvas, HudDock.GetRecipeSpace(overviewTasks?.Height ?? 0, textScale, settings.ShowsHudHeadings));
        var fullHeight = HudDock.Create(overviewTasks?.Height ?? 0, overviewRecipes?.Height ?? 0, settings.ShowsHudHeadings).Height;
        var orderedTasks = PinnedTasksLayout.Order(tasks);
        Guid[] recipeIds = [.. recipesHud.ItemIds];
        wasPointerShown = isPointerShownNow;
        isListOpen = isPointerShownNow
            && (isSelecting || settings.ScrollsHudWithWheel)
            && (isListOpen || overviewTasks?.HiddenCount > 0 || overviewRecipes?.HidesEntries == true);

        (PinnedTasksLayout? Tasks, RecipesLayout? Recipes) LayOut(int first)
        {
            if (first == 0 && !isListOpen)
            {
                return (overviewTasks, overviewRecipes);
            }

            if (first >= tasks.Count)
            {
                return (null, recipesHud.CreateScrolledLayout(ui, canvas, fullHeight, first - tasks.Count, first, isBelowTasks: false));
            }

            var scrolledTasks = PinnedTasksLayout.CreateScrolled(orderedTasks, first, fullHeight, recipeIds.Length, Fits, settings.ShowsHudHeadings, FitsBesidePeople);

            if (scrolledTasks.HiddenCount > 0 || recipeIds.Length == 0)
            {
                return (scrolledTasks, recipeIds.Length == 0 ? null : RecipesLayout.Empty);
            }

            var space = HudDock.GetScrolledRecipeSpace(scrolledTasks.Height, fullHeight, settings.ShowsHudHeadings);
            var scrolledRecipes = recipesHud.CreateScrolledLayout(ui, canvas, space, 0, 0, isBelowTasks: true);
            return (scrolledRecipes is { Rows.Count: > 0 } ? scrolledTasks : scrolledTasks.HideRecipes(recipeIds.Length, fullHeight), scrolledRecipes);
        }

        (PinnedTasksLayout? Tasks, RecipesLayout? Recipes) LayOutOverview(int first)
        {
            // Recipes keep space for one name at least, as at the beginning.
            var tasksSpace = fullHeight - (recipeIds.Length > 0 ? RecipesLayout.SpaceForOneName - PinnedTasksLayout.Padding : 0);
            var shownTasks = first < tasks.Count
                ? PinnedTasksLayout.CreateScrolledOverview(orderedTasks, first, tasksSpace, Fits, settings.ShowsHudHeadings, FitsBesidePeople)
                : null;
            var space = HudDock.GetScrolledRecipeSpace(shownTasks?.Height ?? 0, fullHeight, settings.ShowsHudHeadings);
            var shownRecipes = recipesHud.CreateLayout(ui, canvas, space, Math.Max(0, first - tasks.Count), shownTasks is null ? first : 0, isScrolled: true);

            // On a very low sheet, not even one name may fit. The long form always shows something and counts the rest.
            return shownRecipes is { Rows.Count: 0 } ? LayOut(first) : (shownTasks, shownRecipes);
        }

        // Nothing may move under the mouse pointer or the selection without the player's doing.
        var (shownTasks, shownRecipes) = scroll.Fit(
            [.. orderedTasks.Select(task => task.Id), .. recipeIds],
            isSelecting,
            mayFillSpace: !isPointerShownNow,
            LayOut,
            (shown, id) => shown.Tasks?.Rows.Any(row => row.Task.Id == id) == true || shown.Recipes?.Rows.Any(row => row.Item.Id == id) == true,
            shown => shown.Tasks?.HiddenCount > 0 || shown.Recipes?.HidesEntries == true);

        // Without the key, the same place shows the short form of the overview again. The sheet and the uppermost entry stay.
        if (scroll.IsScrolled && !isListOpen)
        {
            (shownTasks, shownRecipes) = LayOutOverview(scroll.First);
        }

        layout = shownTasks;
        recipesHud.Show(shownRecipes);
        scrolledHeight = scroll.IsScrolled || isListOpen ? fullHeight : 0;
    }

    private static (PinnedTaskScope? Heading, Guid Task) GetMotionId(PinnedTaskHeading heading) => (heading.Scope, Guid.Empty);

    /// <inheritdoc />
    public void Dispose()
    {
        KilnUi.Frame -= WriteTexts;
        mouseListener.Dispose();
#if KILN_1
        hudMouse.Dispose();
#endif
        pointerScreen.Dispose();
        pointerTheme.Dispose();
        selectionInput.Dispose();
        panel.Dispose();
    }

    /// <summary>Contains the click areas while the HUD key shows the pointer.</summary>
    private void DrawPointerScreen(UiDraw ui)
    {
        // Switching to another program loses both the pointer and the key release. Without this check the game would
        // stay blocked after the player returns.
        var hasPointer = ui.Pointer is not null;

        if (!panel.IsVisible || (pointerWasSeen && !hasPointer))
        {
            ui.CloseScreen();
            return;
        }

        pointerWasSeen |= hasPointer;
        DrawClickAreas(ui, 0, 0);
    }

    /// <summary>Provides one invisible click area for each task and recipe that this player may complete.</summary>
    /// <param name="ui">Draws the window or screen that contains the areas.</param>
    /// <param name="originX">The left edge of that window on the screen, because positions in it start there.</param>
    /// <param name="originY">The upper edge of that window on the screen.</param>
    private void DrawClickAreas(UiDraw ui, float originX, float originY)
    {
        using var hover = ui.PushColor(UiColorSlot.ButtonHovered, canvas.Palette.Hover);
        recipesHud.DrawPointerAreas(ui, originX, originY);

        if (!panel.IsVisible || layout is null)
        {
            return;
        }

        var scale = HudDrawing.GetScale(area, settings.HudTextScale);

        foreach (var row in layout.Rows.Where(row => row.Task.CanComplete))
        {
            ui.SetCursor(
                area.X - originX,
                area.Y - originY + ((motion.GetTop((null, row.Task.Id), row.Top) - (PinnedTasksLayout.RowGap / 2)) * scale));

            if (ui.Button(
                $"##hud-task-{row.Task.Id}",
                area.Width,
                (row.Height + PinnedTasksLayout.RowGap) * scale))
            {
                ToggleTask(row.Task);
            }
        }
    }

    /// <summary>Scrolls the HUD while a pointer is shown. Kiln runs no key bindings for the wheel then.</summary>
    private bool OnMouseInput(KeyPress press)
    {
        if (press.VirtualKey is not (WheelUp or WheelDown) || !settings.ScrollsHudWithWheel || !IsPointerOnHud)
        {
            return false;
        }

        scroll.Scroll(press.VirtualKey == WheelUp ? -1 : 1);
        return true;
    }

    /// <summary>Ticks off the selected task or recipe, or reopens it. Ingredient lists have nothing to tick off.</summary>
    private void ToggleEntry(Guid id)
    {
        if (layout?.Rows.FirstOrDefault(row => row.Task.Id == id) is not { } row)
        {
            recipesHud.Toggle(id);
        }
        else if (row.Task.CanComplete)
        {
            ToggleTask(row.Task);
        }
    }

    private void ToggleTask(PinnedTask task)
    {
        // A server needs a moment to answer. A second click before that would ask for the same change again.
        if (requestedStates.ContainsKey(task.Id))
        {
            return;
        }

        var expiresAt = Environment.TickCount64 + AnswerTimeoutMilliseconds;
        requestedStates[task.Id] = (!task.IsOpen, expiresAt);
        reportErrorsUntil = expiresAt;
        tasksWindow.SetTaskCompleted(task.Id, isCompleted: task.IsOpen);
    }

    /// <summary>Forgets clicks that were answered, refused, or not answered in time.</summary>
    private void UpdateRequestedStates(IReadOnlyList<PinnedTask> tasks, bool isPointerShown)
    {
        if (requestedStates.Count == 0)
        {
            return;
        }

        if (!isPointerShown)
        {
            requestedStates.Clear();
            return;
        }

        var tickCount = Environment.TickCount64;

        foreach (var (taskId, requested) in requestedStates.ToArray())
        {
            if (tickCount >= requested.ExpiresAt
                || tasks.FirstOrDefault(task => task.Id == taskId) is not { } task
                || task.IsOpen == requested.IsOpen)
            {
                requestedStates.Remove(taskId);
            }
        }
    }

    /// <summary>Shows why a click had no effect, because the panel has no room for messages.</summary>
    private void ReportRefusedChange()
    {
        if (reportErrorsUntil == 0)
        {
            return;
        }

        if (tasksWindow.LastActionError is { } error)
        {
            Hud.Toast(error, ToastKind.Warning);
            requestedStates.Clear();
            reportErrorsUntil = 0;
        }
        else if (Environment.TickCount64 >= reportErrorsUntil)
        {
            reportErrorsUntil = 0;
        }
    }

    private bool IsShownAsOpen(PinnedTask task) =>
        requestedStates.TryGetValue(task.Id, out var requested) ? requested.IsOpen : task.IsOpen;

    private static UiThemeSpec CreatePointerThemeSpec() => new()
    {
        Base = UiStyle.Game,
        Background = 0,
        Rounding = 4,
        Colors =
        {
            [UiColorSlot.WindowBg] = ParchmentStyle.Transparent,
            [UiColorSlot.Button] = ParchmentStyle.Transparent,
            [UiColorSlot.ButtonHovered] = HudPalette.Parchment.Hover,
            [UiColorSlot.ButtonActive] = new Color(120, 74, 28, 90)
        },
        Vars =
        {
            [UiStyleVar.WindowPadding] = (0, 0),
            [UiStyleVar.WindowBorderSize] = (0, 0),
            [UiStyleVar.FrameBorderSize] = (0, 0),
            // Rows touch each other. Kiln's item spacing would not move them, because every row has a fixed position.
            [UiStyleVar.FramePadding] = (0, 0)
        }
    };

    private PinnedTasksLayout CreateExampleLayout(Func<string, bool> fits, Func<string, bool>? fitsBesidePeople = null)
    {
        PinnedTask[] examples =
        [
            new(Guid.Empty, text("hud.exampleHigh"), TaskPriority.High, true, Scope: PinnedTaskScope.World),
            new(Guid.Empty, text("hud.exampleNormal"), TaskPriority.Normal, true),
            new(Guid.Empty, text("hud.exampleLow"), TaskPriority.Low, true, Scope: PinnedTaskScope.World)
        ];

        return PinnedTasksLayout.Create(examples, fits, settings.ShowsHudHeadings, fitsBesidePeople);
    }

    private void DrawTasks(PinnedTasksLayout contents, RenderFrameEvent frame, bool isPointerShown, bool isExample = false)
    {
        var draw = frame.Draw;
        var palette = canvas.Palette;
        var scale = HudDrawing.GetScale(area, settings.HudTextScale);
        var tickCount = Environment.TickCount64;
        var left = area.X + (PinnedTasksLayout.SidePadding * scale);
        var titleLeft = left + (MarksWidth * scale);

        float GetTop((PinnedTaskScope?, Guid) id, float top) => isExample ? top : motion.GetTop(id, top);

        float GetOpacity(PinnedTaskRow row) => isExample
            ? 1
            : motion.GetOpacity((null, row.Task.Id), tickCount)
                * (isPointerShown ? 1 : effects.GetOpacity(row.Task.Id, !row.Task.IsOpen, tickCount));

        var y = area.Y + (PinnedTasksLayout.Padding * scale);

        if (contents.HiddenAbove > 0)
        {
            canvas.Write(titleLeft, y, $"+{contents.HiddenAbove} {text("hud.more")}", palette.FadedInk, HintTextSize * scale);
        }

        foreach (var heading in contents.Headings)
        {
            var id = GetMotionId(heading);

            // A heading disappears together with its last task.
            var headingOpacity = isExample
                ? 1
                : MathF.Min(
                    motion.GetOpacity(id, tickCount),
                    GetLeavingOpacity(contents.Rows.Where(row => row.Task.Scope == heading.Scope), isPointerShown, tickCount));
            var headingTop = area.Y + (GetTop(id, heading.Top) * scale);

            if (!settings.ShowsHudHeadings)
            {
                canvas.DrawSeparator(draw, area, headingTop, scale, headingOpacity);
                continue;
            }

            canvas.Write(
                left,
                headingTop,
                text($"hud.{heading.Scope.ToString().ToLowerInvariant()}"),
                HudDrawing.Fade(palette.FadedInk, headingOpacity),
                HeadingTextSize * scale,
                isBold: true);
        }

        foreach (var row in contents.Rows)
        {
            var isOpen = IsShownAsOpen(row.Task);
            var opacity = GetOpacity(row);
            var titleColor = HudDrawing.Fade(isOpen ? palette.Ink : palette.FadedInk, opacity);
            y = area.Y + (GetTop((null, row.Task.Id), row.Top) * scale);

            if (!isExample && scroll.SelectedId == row.Task.Id)
            {
                HudDrawing.DrawSelection(area, y, row.Height, scale, palette.Hover, draw);
            }

            if (effects.GetGlowProgress(row.Task.Id, tickCount) is { } progress)
            {
                HudDrawing.DrawFlash(progress, area, y, row.Height, scale, canvas.FlashOpacity, draw);
            }

            // While a pointer can tick off tasks, and for a completed one, a checkbox in the priority's colour replaces the marks.
            if (!settings.UsesPriorities)
            {
                DrawRoundCheckbox(HudDrawing.Fade(palette.FadedInk, opacity * canvas.Opacity), !isOpen, left, y + (((PinnedTasksLayout.LineHeight - CheckboxSize) / 2) * scale), scale, draw, palette, canvas.OutlineStrength);
            }
            else if (!isOpen || (ShowsCheckboxes && row.Task.CanComplete))
            {
                var boxTop = y + (((PinnedTasksLayout.LineHeight - CheckboxSize) / 2) * scale);
                DrawCheckbox(HudDrawing.Fade(palette.GetPriority(row.Task.Priority), opacity * canvas.Opacity), !isOpen, left, boxTop, scale, draw, palette, canvas.OutlineStrength);
            }
            else
            {
                var marksTop = y + (((PinnedTasksLayout.LineHeight - MarkSize) / 2) * scale);
                DrawMarks(palette, row.Task.Priority, left, marksTop, scale, draw, opacity * canvas.Opacity, canvas.OutlineStrength);
            }

            if (row.Task.BelongsToEveryone)
            {
                canvas.DrawPeople(draw, area.X + area.Width - (PinnedTasksLayout.SidePadding * scale), y, scale, opacity);
            }

            foreach (var line in row.Lines)
            {
                canvas.Write(titleLeft, y, line, titleColor, TextSize * scale, isStruck: !isOpen);
                y += PinnedTasksLayout.LineHeight * scale;
            }
        }

        if (contents.HiddenCount > 0)
        {
            var height = isExample ? contents.Height : motion.Height;
            canvas.Write(
                titleLeft,
                area.Y + ((height - PinnedTasksLayout.Padding - PinnedTasksLayout.LineHeight) * scale),
                $"+{contents.HiddenCount} {text("hud.more")}",
                palette.FadedInk,
                HintTextSize * scale);
        }
    }

    internal static void DrawCheckbox(Color color, bool isTicked, float left, float top, float scale, RenderDraw draw, HudPalette palette, float outlineStrength)
    {
        void FillInset(float inset, Color fill) => draw.FillRect(
            left + (inset * scale),
            top + (inset * scale),
            left + ((CheckboxSize - inset) * scale),
            top + ((CheckboxSize - inset) * scale),
            fill,
            3 * scale);

        if (outlineStrength > 0)
        {
            FillInset(-OutlineWidth, HudDrawing.Fade(palette.Outline, color.A / 255f * outlineStrength));
        }

        FillInset(0, color);
        FillInset(2, HudDrawing.Fade(palette.BoxFill, color.A / 255f));

        if (isTicked)
        {
            FillInset(5, color);
        }
    }

    /// <summary>Draws the round checkbox of the task window, which replaces the marks while priorities are off.</summary>
    private static void DrawRoundCheckbox(Color color, bool isTicked, float left, float top, float scale, RenderDraw draw, HudPalette palette, float outlineStrength)
    {
        var radius = CheckboxSize / 2 * scale;

        if (outlineStrength > 0)
        {
            // The inside stays nearly clear, so that the circle does not draw more attention than the text.
            var strength = color.A / 255f * outlineStrength;
            draw.FillCircle(left + radius, top + radius, radius, HudDrawing.Fade(palette.Outline, strength * 0.15f));
            draw.Circle(left + radius, top + radius, radius, HudDrawing.Fade(palette.Outline, strength * 0.7f), MathF.Max(3, 3.5f * scale));
        }

        draw.Circle(left + radius, top + radius, radius, color, MathF.Max(1, 1.5f * scale));

        if (isTicked)
        {
            draw.FillCircle(left + radius, top + radius, radius / 2, color);
        }
    }

    /// <summary>Draws the same three marks as the task window.</summary>
    private static void DrawMarks(HudPalette palette, TaskPriority priority, float left, float top, float scale, RenderDraw draw, float opacity, float outlineStrength)
    {
        var size = MarkSize * scale;
        var color = palette.GetPriority(priority);

        for (var index = 0; index < 3; index++)
        {
            var markLeft = left + (index * MarkStep * scale);
            var isFilled = index < LocalTasksWindow.PriorityMarkCount(priority);

            if (outlineStrength > 0)
            {
                var outline = OutlineWidth * scale;
                draw.FillRect(
                    markLeft - outline,
                    top - outline,
                    markLeft + size + outline,
                    top + size + outline,
                    HudDrawing.Fade(palette.Outline, opacity * outlineStrength * 0.8f),
                    (size / 2) + outline);
            }

            draw.FillRect(markLeft, top, markLeft + size, top + size, HudDrawing.Fade(isFilled ? color : palette.FaintInk, opacity), size / 2);
        }
    }
}
