using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Runtime;
using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Shows the open pinned tasks while playing.
/// </summary>
/// <remarks>
/// Kiln owns the position, size, and visibility chosen by the player on its own HUD page. This class only supplies the
/// default placement and draws inside the panel.
/// While the player holds the pointer key, an invisible full-screen Kiln screen takes the mouse and keyboard. It only
/// contains the click areas; the panel itself is always drawn in the same place by <see cref="Draw"/>.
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
    private const long LayoutRefreshMilliseconds = 1000;
    private const long AnswerTimeoutMilliseconds = 2000;

    private readonly Func<string, string> text;
    private readonly LocalTasksWindow tasksWindow;
    private readonly ClientSettings settings;
    private readonly RecipesHud recipesHud;
    private readonly HudPanel panel;
    private readonly UiTheme pointerTheme;
    private readonly UiScreen pointerScreen;

    // Clicks whose result has not arrived yet, with the state they ask for. Used on the render thread only.
    private readonly Dictionary<Guid, (bool IsOpen, long ExpiresAt)> requestedStates = [];
    private long reportErrorsUntil;
    private volatile bool pointerWasSeen;

    // Lets completed tasks light up and stay for a moment, or until the pointer key is released.
    private readonly CompletionEffects<Guid> effects = new();

    // Moves the rows and the headings. A heading has a list and no task.
    private readonly HudMotion<(PinnedTaskScope? Heading, Guid Task)> motion = new();

    private readonly HudCanvas canvas;
    private readonly PinnedTasksLayout exampleLayout;
    private IReadOnlyList<PinnedTask>? layoutTasks;
    private long layoutExpiresAt;
    private PinnedTasksLayout? layout;

    // The tasks whose titles must be wrapped again. The mod's fonts can only be measured while texts are written.
    private IReadOnlyList<PinnedTask>? tasksToLayOut;
    private HudArea area;

    /// <summary>Registers the panel. Must be called while the client mod loads.</summary>
    /// <param name="text">Returns localized text.</param>
    /// <param name="tasksWindow">Supplies the pinned tasks and changes them.</param>
    /// <param name="recipesHud">Draws the noted recipes and shares the mouse pointer.</param>
    /// <param name="settings">Contains what the player wants to see.</param>
    public PinnedTasksHud(
        Func<string, string> text,
        LocalTasksWindow tasksWindow,
        RecipesHud recipesHud,
        ClientSettings settings)
    {
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.tasksWindow = tasksWindow ?? throw new ArgumentNullException(nameof(tasksWindow));
        this.recipesHud = recipesHud ?? throw new ArgumentNullException(nameof(recipesHud));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));

        canvas = new HudCanvas(tasksWindow.Parchment, settings);
        exampleLayout = CreateExampleLayout();

        panel = Hud.Panel("pinned-tasks", new HudPanelOptions
        {
            Title = text("hud.title"),
            Width = PinnedTasksLayout.PanelWidth,
            Height = PinnedTasksLayout.PanelHeight,
            Units = HudPanelUnits.Canvas1080,
            Anchor = HudAnchor.MiddleRight,
            OffsetX = -DistanceFromScreenEdge,
            PlayHudOnly = true
        });

        pointerTheme = KilnUi.Themes.Define("hud-pointer", CreatePointerThemeSpec());
        pointerScreen = KilnUi.Screen(text("hud.title"), DrawPointerScreen, new UiScreenOptions
        {
            FullScreen = true,
            DimBackground = false,
            TitleBar = false,
            CloseButton = false,
            Theme = pointerTheme
        });

        KilnUi.Frame += WriteTexts;
    }

    private bool IsAnyPanelVisible => panel.IsVisible || recipesHud.IsVisible;

    /// <summary>
    /// Shows the mouse pointer, so that pinned tasks can be ticked off. Does nothing when no panel is visible.
    /// </summary>
    /// <remarks>Kiln takes the mouse and keyboard until <see cref="EndPointer"/>. A running character keeps running.</remarks>
    public void BeginPointer()
    {
        // The task window already shows the pointer and has its own checkboxes.
        if (!IsAnyPanelVisible || tasksWindow.IsOpenOnScreen || pointerScreen.IsOpen)
        {
            return;
        }

        pointerWasSeen = false;
        pointerScreen.Open();
    }

    /// <summary>Gives the mouse back to the game.</summary>
    public void EndPointer()
    {
        pointerScreen.Close();
    }

    /// <summary>Draws the panel for one frame.</summary>
    public void Draw(RenderFrameEvent frame)
    {
        var isPointerShown = pointerScreen.IsOpen;
        canvas.Clear();
        tasksToLayOut = null;
        DrawTasks(frame, isPointerShown);
        recipesHud.Draw(frame, canvas, isPointerShown);
    }

    private void DrawTasks(RenderFrameEvent frame, bool isPointerShown)
    {
        var tasks = settings.IsHudEnabled && frame.Screen.InGame ? tasksWindow.GetPinnedTasks(effects.WatchedIds) : [];
        ReportRefusedChange();
        UpdateRequestedStates(tasks, isPointerShown);

        // The panel stays visible beside the F8 window, so that pinning a task shows its effect at once.
        panel.Visible = tasks.Count > 0 && !frame.MenuOpen && HudDrawing.IsPlaying(frame.Screen);

        if (!frame.Screen.InGame)
        {
            effects.Reset();
        }

        if (tasks.Count == 0)
        {
            motion.Reset();
        }

        if (panel.IsArranging)
        {
            // Examples show the player where the panel is, even when nothing is pinned.
            if (panel.Scale > 0)
            {
                DrawContents(exampleLayout, frame, isPointerShown: false, isExample: true);
            }

            return;
        }

        if (!panel.Visible || !panel.IsVisible)
        {
            layout = null;
            return;
        }

        effects.Update(
            tasks.Select(task => (task.Id, !task.IsOpen)),
            Environment.TickCount64,
            settings.ShowsHudEffects,
            keepsDone: isPointerShown);

        // The regular refresh also replaces a layout that was measured before Kiln had loaded the font.
        if (layout is null || !ReferenceEquals(layoutTasks, tasks) || Environment.TickCount64 >= layoutExpiresAt)
        {
            tasksToLayOut = tasks;
        }

        if (layout is not null)
        {
            motion.Update(
                layout.Headings.Select(heading => (((PinnedTaskScope?)heading.Scope, Guid.Empty), heading.Top))
                    .Concat(layout.Rows.Select(row => (((PinnedTaskScope?)null, row.Task.Id), row.Top))),
                layout.Height,
                Environment.TickCount64,
                settings.ShowsHudEffects);
            DrawContents(layout, frame, isPointerShown);
        }
    }

    /// <summary>Writes the texts of both panels, then prepares changed contents for the next frame.</summary>
    private void WriteTexts(UiDraw ui)
    {
        canvas.Flush(ui);
        recipesHud.UpdateLayout(ui, canvas);

        if (tasksToLayOut is not { } tasks)
        {
            return;
        }

        const float titleWidth = PinnedTasksLayout.PanelWidth - (2 * PinnedTasksLayout.SidePadding) - MarksWidth;
        layout = PinnedTasksLayout.Create(tasks, line => canvas.MeasureWidth(ui, line, TextSize) <= titleWidth);
        layoutTasks = tasks;
        layoutExpiresAt = Environment.TickCount64 + LayoutRefreshMilliseconds;
        tasksToLayOut = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        KilnUi.Frame -= WriteTexts;
        pointerScreen.Dispose();
        pointerTheme.Dispose();
        panel.Dispose();
    }

    /// <summary>Provides one invisible click area for each task that this player may complete.</summary>
    private void DrawPointerScreen(UiDraw ui)
    {
        // Switching to another program loses both the pointer and the key release. Without this check the game would
        // stay blocked after the player returns.
        var hasPointer = ui.Pointer is not null;

        if (!IsAnyPanelVisible || (pointerWasSeen && !hasPointer))
        {
            ui.CloseScreen();
            return;
        }

        pointerWasSeen |= hasPointer;
        recipesHud.DrawPointerAreas(ui);

        if (!panel.IsVisible || layout is null)
        {
            return;
        }

        var scale = area.Width / PinnedTasksLayout.PanelWidth;

        foreach (var row in layout.Rows.Where(row => row.Task.CanComplete))
        {
            ui.SetCursor(area.X, area.Y + ((motion.GetTop((null, row.Task.Id), row.Top) - (PinnedTasksLayout.RowGap / 2)) * scale));

            if (ui.Button(
                $"##hud-task-{row.Task.Id}",
                PinnedTasksLayout.PanelWidth * scale,
                (row.Height + PinnedTasksLayout.RowGap) * scale))
            {
                ToggleTask(row.Task);
            }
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
            [UiColorSlot.ButtonHovered] = new Color(120, 74, 28, 50),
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

    private PinnedTasksLayout CreateExampleLayout()
    {
        PinnedTask[] examples =
        [
            new(Guid.Empty, text("hud.exampleHigh"), TaskPriority.High, true, Scope: PinnedTaskScope.World),
            new(Guid.Empty, text("hud.exampleNormal"), TaskPriority.Normal, true),
            new(Guid.Empty, text("hud.exampleLow"), TaskPriority.Low, true, Scope: PinnedTaskScope.World)
        ];

        return PinnedTasksLayout.Create(examples, _ => true);
    }

    private void DrawContents(PinnedTasksLayout contents, RenderFrameEvent frame, bool isPointerShown, bool isExample = false)
    {
        area = HudDrawing.GetArea(panel);
        var draw = frame.Draw;
        var scale = area.Width / PinnedTasksLayout.PanelWidth;
        var tickCount = Environment.TickCount64;
        var left = area.X + (PinnedTasksLayout.SidePadding * scale);
        var titleLeft = left + (MarksWidth * scale);
        var sheet = area with { Height = (isExample ? contents.Height : motion.Height) * scale };

        float GetTop((PinnedTaskScope?, Guid) id, float top) => isExample ? top : motion.GetTop(id, top);

        float GetOpacity(PinnedTaskRow row) => isExample
            ? 1
            : motion.GetOpacity((null, row.Task.Id), tickCount)
                * (isPointerShown ? 1 : effects.GetOpacity(row.Task.Id, !row.Task.IsOpen, tickCount));

        // A heading, and in the end the sheet, disappears together with its last task.
        var sheetOpacity = isExample ? 1 : MathF.Min(motion.GetSheetOpacity(tickCount), LeavingOpacity(contents.Rows));

        float LeavingOpacity(IEnumerable<PinnedTaskRow> rows) => isPointerShown || isExample
            ? 1
            : rows.Select(row => effects.GetOpacity(row.Task.Id, !row.Task.IsOpen, tickCount)).DefaultIfEmpty(1).Max();

        var y = area.Y + (PinnedTasksLayout.Padding * scale);
        canvas.DrawSheet(draw, sheet, sheetOpacity);

        foreach (var heading in contents.Headings)
        {
            var id = ((PinnedTaskScope?)heading.Scope, Guid.Empty);
            var headingOpacity = MathF.Min(
                isExample ? 1 : motion.GetOpacity(id, tickCount),
                LeavingOpacity(contents.Rows.Where(row => row.Task.Scope == heading.Scope)));
            canvas.Write(
                left,
                area.Y + (GetTop(id, heading.Top) * scale),
                text($"hud.{heading.Scope.ToString().ToLowerInvariant()}"),
                HudDrawing.Fade(ParchmentStyle.FadedInk, headingOpacity),
                HeadingTextSize * scale,
                isHeading: true);
        }

        foreach (var row in contents.Rows)
        {
            var isOpen = IsShownAsOpen(row.Task);
            var opacity = GetOpacity(row);
            var titleColor = HudDrawing.Fade(isOpen ? ParchmentStyle.Ink : ParchmentStyle.FadedInk, opacity);
            y = area.Y + (GetTop((null, row.Task.Id), row.Top) * scale);

            if (effects.GetGlowProgress(row.Task.Id, tickCount) is { } progress)
            {
                HudDrawing.DrawRowGlow(progress, sheet, y, row.Height, scale, draw);
            }

            // While the pointer is shown, and for a completed task, a checkbox in the priority's colour replaces the marks.
            if (!isOpen || (isPointerShown && row.Task.CanComplete))
            {
                var boxTop = y + (((PinnedTasksLayout.LineHeight - CheckboxSize) / 2) * scale);
                DrawCheckbox(HudDrawing.Fade(LocalTasksWindow.PriorityColor(row.Task.Priority), opacity), !isOpen, left, boxTop, scale, draw);
            }
            else
            {
                var marksTop = y + (((PinnedTasksLayout.LineHeight - MarkSize) / 2) * scale);
                DrawMarks(row.Task.Priority, left, marksTop, scale, draw, opacity);
            }

            foreach (var line in row.Lines)
            {
                canvas.Write(titleLeft, y, line, titleColor, TextSize * scale, isStruck: !isOpen);
                y += PinnedTasksLayout.LineHeight * scale;
            }
        }

        if (contents.HiddenTaskCount > 0)
        {
            canvas.Write(
                titleLeft,
                y + (PinnedTasksLayout.RowGap * scale),
                $"+{contents.HiddenTaskCount} {text("hud.more")}",
                ParchmentStyle.FadedInk,
                HintTextSize * scale);
        }
    }

    internal static void DrawCheckbox(Color color, bool isTicked, float left, float top, float scale, RenderDraw draw)
    {
        void FillInset(float inset, Color fill) => draw.FillRect(
            left + (inset * scale),
            top + (inset * scale),
            left + ((CheckboxSize - inset) * scale),
            top + ((CheckboxSize - inset) * scale),
            fill,
            3 * scale);

        FillInset(0, color);
        FillInset(2, new Color(244, 224, 184, color.A));

        if (isTicked)
        {
            FillInset(5, color);
        }
    }

    /// <summary>Draws the same three marks as the task window.</summary>
    private static void DrawMarks(TaskPriority priority, float left, float top, float scale, RenderDraw draw, float opacity)
    {
        var size = MarkSize * scale;
        var color = LocalTasksWindow.PriorityColor(priority);

        for (var index = 0; index < 3; index++)
        {
            var markLeft = left + (index * MarkStep * scale);
            var isFilled = index < LocalTasksWindow.PriorityMarkCount(priority);
            draw.FillRect(markLeft, top, markLeft + size, top + size, HudDrawing.Fade(isFilled ? color : ParchmentStyle.FaintInk, opacity), size / 2);
        }
    }
}
