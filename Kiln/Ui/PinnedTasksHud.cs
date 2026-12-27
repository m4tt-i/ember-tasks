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
    private const long AnswerTimeoutMilliseconds = 2000;

    internal static readonly Color BackgroundColor = new(18, 14, 10, 165);
    internal static readonly Color HeadingColor = new(232, 198, 132);
    internal static readonly Color TextColor = new(240, 231, 212);
    internal static readonly Color HintColor = new(190, 176, 150);
    internal static readonly Color CompletedColor = new(176, 164, 140);
    private static readonly Color EmptyMarkColor = new(240, 231, 212, 60);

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

    private IReadOnlyList<PinnedTask>? layoutTasks;
    private float layoutScale;
    private PinnedTasksLayout? layout;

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

        panel = Hud.Panel("pinned-tasks", new HudPanelOptions
        {
            Title = text("hud.title"),
            Width = PinnedTasksLayout.PanelWidth,
            Height = PinnedTasksLayout.PanelHeight,
            Units = HudPanelUnits.Canvas1080,
            Anchor = HudAnchor.MiddleRight,
            OffsetX = -DistanceFromScreenEdge,
            PlayHudOnly = true,
            Preview = DrawPreview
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
        recipesHud.Draw(frame, isPointerShown);
        var tasks = settings.IsHudEnabled && frame.Screen.InGame ? tasksWindow.GetPinnedTasks(effects.WatchedIds) : [];
        ReportRefusedChange();
        UpdateRequestedStates(tasks, isPointerShown);

        // The panel stays visible beside the F8 window, so that pinning a task shows its effect at once.
        panel.Visible = tasks.Count > 0 && !frame.MenuOpen && HudDrawing.IsPlaying(frame.Screen);

        if (!frame.Screen.InGame)
        {
            effects.Reset();
        }

        if (!panel.Visible || !panel.IsVisible)
        {
            return;
        }

        effects.Update(
            tasks.Select(task => (task.Id, !task.IsOpen)),
            Environment.TickCount64,
            settings.ShowsHudEffects,
            keepsDone: isPointerShown);

        var scale = panel.Scale;
        var draw = frame.Draw;

        if (layout is null || !ReferenceEquals(layoutTasks, tasks) || layoutScale != scale)
        {
            var titleWidth = (PinnedTasksLayout.PanelWidth - (2 * PinnedTasksLayout.Padding) - MarksWidth) * scale;
            layout = PinnedTasksLayout.Create(tasks, line => draw.MeasureText(line, TextSize * scale).Width <= titleWidth);
            layoutTasks = tasks;
            layoutScale = scale;
        }

        DrawContents(
            layout,
            panel.Rect,
            scale,
            isPointerShown,
            (x0, y0, x1, y1, color, rounding) => draw.FillRect(x0, y0, x1, y1, color, rounding),
            (x, y, line, color, size) => draw.Text(x, y, line, color, size),
            (line, size) => draw.MeasureText(line, size).Width);
    }

    /// <inheritdoc />
    public void Dispose()
    {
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

        var rect = panel.Rect;
        var scale = panel.Scale;

        foreach (var row in layout.Rows.Where(row => row.Task.CanComplete))
        {
            ui.SetCursor(rect.X, rect.Y + ((row.Top - (PinnedTasksLayout.RowGap / 2)) * scale));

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
            [UiColorSlot.ButtonHovered] = new Color(255, 232, 184, 36),
            [UiColorSlot.ButtonActive] = new Color(255, 232, 184, 64)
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

    /// <summary>Draws example tasks while the player arranges the HUD, even when nothing is pinned.</summary>
    private void DrawPreview(UiDraw ui)
    {
        PinnedTask[] examples =
        [
            new(Guid.Empty, text("hud.exampleHigh"), TaskPriority.High, true, Scope: PinnedTaskScope.World),
            new(Guid.Empty, text("hud.exampleNormal"), TaskPriority.Normal, true),
            new(Guid.Empty, text("hud.exampleLow"), TaskPriority.Low, true, Scope: PinnedTaskScope.World)
        ];

        DrawContents(
            PinnedTasksLayout.Create(examples, _ => true),
            panel.Rect,
            panel.Scale,
            isPointerShown: false,
            (x0, y0, x1, y1, color, rounding) => ui.DrawRect(UiLayer.Background, x0, y0, x1, y1, color, rounding),
            (x, y, line, color, size) => ui.DrawText(UiLayer.Background, x, y, line, color, size),
            measureWidth: null);
    }

    private void DrawContents(
        PinnedTasksLayout contents,
        UiRect rect,
        float scale,
        bool isPointerShown,
        Action<float, float, float, float, Color, float> fillRect,
        Action<float, float, string, Color, float> drawText,
        Func<string, float, float>? measureWidth)
    {
        var left = rect.X + (PinnedTasksLayout.Padding * scale);
        var tickCount = Environment.TickCount64;
        var y = rect.Y + (PinnedTasksLayout.Padding * scale);

        fillRect(
            rect.X,
            rect.Y,
            rect.X + (PinnedTasksLayout.PanelWidth * scale),
            rect.Y + (contents.Height * scale),
            BackgroundColor,
            6 * scale);
        var titleLeft = left + (MarksWidth * scale);

        foreach (var heading in contents.Headings)
        {
            var headingText = text($"hud.{heading.Scope.ToString().ToLowerInvariant()}");
            drawText(left, rect.Y + (heading.Top * scale), headingText, HeadingColor, HeadingTextSize * scale);
        }

        foreach (var row in contents.Rows)
        {
            var isOpen = IsShownAsOpen(row.Task);
            var opacity = isPointerShown ? 1 : effects.GetOpacity(row.Task.Id, tickCount);
            var titleColor = HudDrawing.Fade(isOpen ? TextColor : CompletedColor, opacity);
            y = rect.Y + (row.Top * scale);

            if (effects.GetGlowProgress(row.Task.Id, tickCount) is { } progress)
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

            // While the pointer is shown, and for a completed task, a checkbox in the priority's colour replaces the marks.
            if (!isOpen || (isPointerShown && row.Task.CanComplete))
            {
                var boxTop = y + (((PinnedTasksLayout.LineHeight - CheckboxSize) / 2) * scale);
                DrawCheckbox(HudDrawing.Fade(PriorityColor(row.Task.Priority), opacity), !isOpen, left, boxTop, scale, fillRect);
            }
            else
            {
                var marksTop = y + (((PinnedTasksLayout.LineHeight - MarkSize) / 2) * scale);
                DrawMarks(row.Task.Priority, left, marksTop, scale, fillRect);
            }

            foreach (var line in row.Lines)
            {
                drawText(titleLeft, y, line, titleColor, TextSize * scale);

                if (!isOpen && measureWidth is not null)
                {
                    var strikeTop = y + (TextSize * 0.55f * scale);
                    fillRect(
                        titleLeft,
                        strikeTop,
                        titleLeft + measureWidth(line, TextSize * scale),
                        strikeTop + MathF.Max(1, 1.5f * scale),
                        titleColor,
                        0);
                }

                y += PinnedTasksLayout.LineHeight * scale;
            }
        }

        if (contents.HiddenTaskCount > 0)
        {
            drawText(
                titleLeft,
                y + (PinnedTasksLayout.RowGap * scale),
                $"+{contents.HiddenTaskCount} {text("hud.more")}",
                HintColor,
                HintTextSize * scale);
        }
    }

    internal static void DrawCheckbox(
        Color color,
        bool isTicked,
        float left,
        float top,
        float scale,
        Action<float, float, float, float, Color, float> fillRect)
    {
        void FillInset(float inset, Color fill) => fillRect(
            left + (inset * scale),
            top + (inset * scale),
            left + ((CheckboxSize - inset) * scale),
            top + ((CheckboxSize - inset) * scale),
            fill,
            3 * scale);

        FillInset(0, color);
        FillInset(2, new Color(18, 14, 10, color.A));

        if (isTicked)
        {
            FillInset(4, color);
        }
    }

    /// <summary>Gets the priority colours of the task window, brightened for a dark background.</summary>
    internal static Color PriorityColor(TaskPriority priority) => priority switch
    {
        TaskPriority.High => new Color(240, 96, 76),
        TaskPriority.Normal => new Color(240, 172, 64),
        _ => new Color(122, 180, 224)
    };

    /// <summary>Draws the same three marks as the task window.</summary>
    private static void DrawMarks(
        TaskPriority priority,
        float left,
        float top,
        float scale,
        Action<float, float, float, float, Color, float> fillRect)
    {
        var size = MarkSize * scale;
        var color = PriorityColor(priority);

        for (var index = 0; index < 3; index++)
        {
            var markLeft = left + (index * MarkStep * scale);
            var isFilled = index < LocalTasksWindow.PriorityMarkCount(priority);
            fillRect(markLeft, top, markLeft + size, top + size, isFilled ? color : EmptyMarkColor, size / 2);
        }
    }
}
