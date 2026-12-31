using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Crafting;
using EmberTasks.Kiln.Networking;
using EmberTasks.Kiln.Runtime;
using EmberTasks.Kiln.Storage;
using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Provides the client window for managing local and hosted-world Ember Tasks.
/// </summary>
/// <remarks>
/// Rendering reads immutable task snapshots. Local changes are posted to the client main thread; hosted-world changes
/// are posted to the server tick thread. Rendering never performs file I/O or accesses Kiln world data directly.
/// </remarks>
internal sealed partial class LocalTasksWindow : IDisposable
{
    private const long TaskTitleDoubleClickWindowMilliseconds = 500;
    private const float PriorityControlWidth = 40;
    private const float DeleteControlWidth = 26;
    private const float PinControlWidth = 26;
    private const float ShareControlWidth = 26;
    private const float SectionEyeWidth = 30;
    private const float CreateControlWidth = 28;
    private const float TextSize = 19;
    private const float HeadingTextSize = 23;
    private const float TitleTextSize = 34;
    private const float NoteTextSize = 15;
    private const float PriorityMarkSize = 7;
    private const float PriorityMarkStep = 10;
    private const float LegendHeight = 30;
    private const long ResizeRetryMilliseconds = 1000;
    private const int MaximumResizeAttempts = 5;
    private const float RowControlsWidth = PinControlWidth + PriorityControlWidth + DeleteControlWidth;
    private const long RepeatedDeleteGuardMilliseconds = 500;

    private readonly Func<string, string> text;
    private readonly TaskManager taskManager = new();
    private readonly TaskCategoryCatalog categoryCatalog = new();
    private readonly TaskPersistenceCoordinator persistence;
    private readonly PinnedTaskStore pins;
    private readonly WorldTaskService worldTasks;
    private readonly ServerCapabilityNetwork serverCapabilities;
    private readonly ServerTaskSnapshotNetwork serverTaskSnapshots;
    private readonly ServerTaskActionNetwork serverTaskActions;
    private readonly Action<Action> postToServer;
    private readonly ParchmentStyle parchment;
    private readonly ClientSettings settings;
    private readonly RecipeNotes recipes;
    private readonly SharedRecipes sharedRecipes;
    private readonly BaseChoice baseChoice;
    private readonly TaskListFilter filter = new();
    private readonly string versionNote;
    private readonly UiWindow window;
    private KeyBinding openBinding;
    private KeyBinding craftsModifier;

    private volatile IReadOnlyList<EmberTask> displayedTasks = [];
    private TaskStorageLoadResult loadResult;
    private EmberTaskId? selectedTaskId;
    private bool selectedTaskIsWorld;
    private Guid? selectedServerTaskId;
    private bool selectedServerTaskIsShared;
    private bool inlineTaskCreationActive;
    private bool inlineTaskIsOnServer;
    private bool focusInlineTaskTitle;
    private string inlineTaskTitle = string.Empty;
    private EmberTaskId? editingTaskId;
    private bool editingTaskIsWorld;
    private Guid? editingServerTaskId;
    private bool editingServerTaskIsShared;
    private bool focusEditingTaskTitle;
    private string editingTaskTitle = string.Empty;
    private string? lastClickedTaskKey;
    private long lastTaskTitleClickTickCount;
    private long lastDeleteTickCount = -RepeatedDeleteGuardMilliseconds;
    private bool personalTasksInitialStateApplied;
    private bool worldTasksInitialStateApplied;
    private bool serverPersonalTasksInitialStateApplied;
    private bool serverSharedTasksInitialStateApplied;
    private float requestedSizeFactor;
    private int resizeAttempts;

    // The first opening after a game start is centred, wherever the window was left before.
    private bool isFirstOpening = true;
    private long lastResizeTickCount;
    private volatile string? actionError;
    private readonly TapOrHold controllerButton = new();
    private readonly ControllerCombination closeCombination = new();
    private bool isRowFocused;
    private UiItem headingItem;
    private readonly Dictionary<HudSection, EyeMotion> eyeMotions = Enum.GetValues<HudSection>().ToDictionary(section => section, _ => new EyeMotion());
    private volatile bool restartFilter;
    private Action? toggleFocusedTask;
    private (object LocalTasks, object WorldTasks, object ServerTasks, object Pins, object KeptIds, object HudSections, object Links, bool UsesPriorities, bool UsesServerTasks, bool CanCompletePersonal, bool CanCompleteShared) shownPinsSource;
    private IReadOnlyList<PinnedTask> shownPins = [];
    private Func<string>? getHudHint;

    /// <summary>
    /// Initializes the task window and loads the private task collection for this client installation.
    /// </summary>
    public LocalTasksWindow(
        string dataDirectory,
        Func<string, string> text,
        WorldTaskService worldTasks,
        ServerCapabilityNetwork serverCapabilities,
        ServerTaskSnapshotNetwork serverTaskSnapshots,
        ServerTaskActionNetwork serverTaskActions,
        Action<Action> postToServer,
        ClientSettings settings,
        RecipeNotes recipes,
        SharedRecipes sharedRecipes,
        BaseChoice baseChoice,
        string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.worldTasks = worldTasks ?? throw new ArgumentNullException(nameof(worldTasks));
        this.serverCapabilities = serverCapabilities ?? throw new ArgumentNullException(nameof(serverCapabilities));
        this.serverTaskSnapshots = serverTaskSnapshots ?? throw new ArgumentNullException(nameof(serverTaskSnapshots));
        this.serverTaskActions = serverTaskActions ?? throw new ArgumentNullException(nameof(serverTaskActions));
        this.postToServer = postToServer ?? throw new ArgumentNullException(nameof(postToServer));
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
        this.sharedRecipes = sharedRecipes ?? throw new ArgumentNullException(nameof(sharedRecipes));
        this.baseChoice = baseChoice ?? throw new ArgumentNullException(nameof(baseChoice));

        persistence = new TaskPersistenceCoordinator(taskManager, categoryCatalog, new LocalTaskStorage(dataDirectory));
        loadResult = persistence.Load();
        pins = new PinnedTaskStore(dataDirectory);
        sharedTaskLinks = new SharedTaskLinks(dataDirectory);

        versionNote = $"v{version}";
        parchment = new ParchmentStyle();

        // The parchment replaces Kiln's frame, title bar, and background. Its proportions are fixed because stretching
        // the picture would distort the torn edges.
        window = KilnUi.Window(
            Text("window.title"),
            Draw,
            new UiWindowOptions
            {
                StartOpen = false,
                Width = ParchmentStyle.WindowWidth,
                Height = ParchmentStyle.WindowHeight,
                Position = (0.5f, 0.5f),
                FirstUsePivot = (0.5f, 0.5f),
                Interactive = true,
                AutoResize = false,
                Resizable = false,
                TitleBar = false,
                BackgroundAlpha = 0,
                // A new id, so the size remembered for the older framed window is not reused.
                PlacementId = "parchment-tasks",
                RememberPlacement = true,
                AcceptDock = true,
                Theme = parchment.Theme
            });

        openBinding = RegisterOpenBinding();
        craftsModifier = RegisterCraftsModifier();

        if (loadResult.CanRestore)
        {
            RefreshDisplayedTasks(CreateQuery());
        }
    }

    /// <summary>
    /// Returns the open pinned tasks from the lists this window currently offers. Call it from the render thread.
    /// </summary>
    /// <remarks>The same list is returned until a task list or a pin changes, so calling it every frame is cheap.</remarks>
    /// <param name="keptIds">Pinned tasks to return even when they are completed. A change needs a new set.</param>
    public IReadOnlyList<PinnedTask> GetPinnedTasks(IReadOnlySet<Guid> keptIds)
    {
        var world = worldTasks.View;
        var server = serverTaskSnapshots.View;
        var canUseServerActions = serverTaskActions.IsAvailable;
        var source = (
            displayedTasks,
            world,
            server,
            pins.PinnedIds,
            keptIds,
            settings.HudSections,
            Links: (object)sharedTaskLinks.Items,
            settings.UsesPriorities,
            UsesServerTasks,
            CanCompletePersonal: canUseServerActions && CanCompleteServerScope(isShared: false),
            CanCompleteShared: canUseServerActions && CanCompleteServerScope(isShared: true));

        if (!ReferenceEquals(shownPinsSource.LocalTasks, source.displayedTasks)
            || !ReferenceEquals(shownPinsSource.WorldTasks, world)
            || !ReferenceEquals(shownPinsSource.ServerTasks, server)
            || !ReferenceEquals(shownPinsSource.Pins, source.PinnedIds)
            || !ReferenceEquals(shownPinsSource.KeptIds, keptIds)
            || !ReferenceEquals(shownPinsSource.HudSections, source.HudSections)
            || !ReferenceEquals(shownPinsSource.Links, source.Links)
            || shownPinsSource.UsesPriorities != source.UsesPriorities
            || shownPinsSource.UsesServerTasks != source.UsesServerTasks
            || shownPinsSource.CanCompletePersonal != source.CanCompletePersonal
            || shownPinsSource.CanCompleteShared != source.CanCompleteShared)
        {
            var tasks = source.UsesServerTasks
                ? GetOwnServerTasks(server).Select(task => FindShared(task, server) is null
                        ? CreatePinnedTask(task, source.CanCompletePersonal, PinnedTaskScope.Personal)
                        : CreatePinnedTask(task, source.CanCompleteShared, PinnedTaskScope.Personal) with { IsShared = true })
                    .Concat(GetOtherSharedTasks(server).Select(task => CreatePinnedTask(task, source.CanCompleteShared, PinnedTaskScope.Shared)))
                : source.displayedTasks.Select(task => CreatePinnedTask(task, PinnedTaskScope.Personal) with { IsShared = FindShared(task) is not null })
                    .Concat(GetOtherWorldTasks(source.displayedTasks, world.Tasks).Select(task => CreatePinnedTask(task, PinnedTaskScope.World)));
            shownPins = PinnedTask.Select(
                tasks
                    .Where(task => source.HudSections.Contains(task.Scope == PinnedTaskScope.Personal ? HudSection.Personal : HudSection.World))
                    // Without priorities, the order must not depend on them either.
                    .Select(task => source.UsesPriorities ? task : task with { Priority = TaskPriority.Normal }),
                source.PinnedIds,
                keptIds);
            shownPinsSource = source;
        }

        return shownPins;
    }

    private static PinnedTask CreatePinnedTask(EmberTask task, PinnedTaskScope scope) =>
        new(task.Id.Value, task.Title, task.Priority, IsOpen(task.Status), CanComplete: true, scope);

    private static PinnedTask CreatePinnedTask(ServerTaskSnapshotTask task, bool canComplete, PinnedTaskScope scope) =>
        new(task.Id, task.Title, task.Priority, IsOpen(task.Status), canComplete, scope);

    private bool ShowsAnyTasks =>
        settings.EnabledSections.Contains(HudSection.Personal) || settings.EnabledSections.Contains(HudSection.World);

    /// <summary>Gets the width of the controls at the end of a task's row.</summary>
    private float TaskControlsWidth => settings.UsesPriorities ? RowControlsWidth : PinControlWidth + DeleteControlWidth;

    /// <summary>Gets whether the window is shown.</summary>
    public bool IsOpenOnScreen => window.Open;

    /// <summary>Gets the reason why the latest change was refused, or null.</summary>
    public string? LastActionError => actionError ?? (UsesServerTasks ? serverTaskActions.LastError : null);

    /// <summary>
    /// Completes or reopens a task by its identifier, in the same way as its checkbox in this window.
    /// </summary>
    /// <remarks>A server still checks the permission. An unknown identifier is ignored.</remarks>
    public void SetTaskCompleted(Guid taskId, bool isCompleted)
    {
        actionError = null;
        serverTaskActions.ClearLastError();

        if (UsesServerTasks)
        {
            var server = serverTaskSnapshots.View;

            if (server.Personal.Tasks.FirstOrDefault(task => task.Id == taskId) is { } personalTask)
            {
                var shared = FindShared(personalTask, server);
                QueueServerStatusChange(shared ?? personalTask, isShared: shared is not null, isCompleted);
            }
            else if (server.Shared.Tasks.FirstOrDefault(task => task.Id == taskId) is { } sharedTask)
            {
                QueueServerStatusChange(sharedTask, isShared: true, isCompleted);
            }

            return;
        }

        if (displayedTasks.FirstOrDefault(task => task.Id.Value == taskId) is { } localTask)
        {
            var shared = FindShared(localTask);
            QueueCompletionChange((shared ?? localTask).Id, isWorld: shared is not null, isCompleted);
        }
        else if (worldTasks.View.Tasks.FirstOrDefault(task => task.Id.Value == taskId) is { } worldTask)
        {
            QueueCompletionChange(worldTask.Id, isWorld: true, isCompleted);
        }
    }

    /// <summary>Adds the HUD switch to the window. Without this call no switch is shown.</summary>
    public void ConnectHud(Func<string> getHint)
    {
        getHudHint = getHint ?? throw new ArgumentNullException(nameof(getHint));
    }

    private static bool IsOpen(EmberTaskStatus status) => status is EmberTaskStatus.Open or EmberTaskStatus.InProgress;

    /// <inheritdoc />
    public void Dispose()
    {
        openBinding.Dispose();
        craftsModifier.Dispose();
        window.Dispose();
        parchment.Dispose();
        persistence.Dispose();
    }

    private void Draw(UiDraw ui)
    {
        if (ui.KeyPressed(UiKey.Escape, claim: true))
        {
            if (IsEditingTaskTitle)
            {
                CancelTaskTitleEdit();
                return;
            }

            if (inlineTaskCreationActive)
            {
                CancelInlineTaskCreation();
                return;
            }

            CloseWindowLayout();
            return;
        }

        HandleNewTaskKey(ui);
        ApplySizeFactor(ui);
        toggleFocusedTask = null;
        filter.OpenOnly = settings.ShowsOpenTasksOnly;
        filter.IgnoresPriorities = !settings.UsesPriorities;

        if (restartFilter)
        {
            restartFilter = false;
            filter.Restart();
            recipeFilter.Restart();
            sharedRecipes.ClearLastError();
        }

        // Font sizes only follow the display scale, so the window's own size factor is applied here.
        using (ui.FontSize(TextSize * window.ContentScale))
        using (parchment.TextFont(ui, string.Empty))
        {
            parchment.DrawSheet(ui, DrawContents);
        }

        HandleControllerButton(ui);
        HandleCloseCombination();
    }

    /// <summary>Closes the window with the same controller buttons that open it.</summary>
    /// <remarks>Kiln does not run controller bindings while a window has the input, so the buttons are read here.</remarks>
    private void HandleCloseCombination()
    {
        var buttons = GetCloseButtons(openBinding.PadKey);
        var areAllDown = false;
        var isAnyDown = false;

        for (var controller = 0; controller < PadInput.Controllers; controller++)
        {
            var state = PadInput.Read(controller);
            areAllDown |= state.IsDown(buttons);
            isAnyDown |= (state.Buttons & buttons) != PadButtons.None;
        }

        if (closeCombination.Update(areAllDown, isAnyDown))
        {
            CloseWindowLayout();
        }
    }

    /// <summary>
    /// Returns the buttons of the player's controller binding, or none if its last button already has a use in the window.
    /// </summary>
    internal static PadButtons GetCloseButtons(KeyChord binding)
    {
        const PadButtons usedInWindow = PadButtons.A | PadButtons.B | PadButtons.Y
            | PadButtons.Up | PadButtons.Down | PadButtons.Left | PadButtons.Right;

        if (!binding.IsPad)
        {
            return PadButtons.None;
        }

        // Kiln numbers its controller keys from 0x200 in the order of the PadButtons bits.
        var button = (PadButtons)(1u << (int)(binding.VirtualKey - 0x200));

        if ((button & usedInWindow) != PadButtons.None)
        {
            return PadButtons.None;
        }

        foreach (var (modifier, heldButton) in new[]
        {
            (KeyMods.PadLB, PadButtons.LB),
            (KeyMods.PadRB, PadButtons.RB),
            (KeyMods.PadLT, PadButtons.LT),
            (KeyMods.PadRT, PadButtons.RT),
            (KeyMods.PadLS, PadButtons.LeftStick),
            (KeyMods.PadRS, PadButtons.RightStick)
        })
        {
            if ((binding.Mods & modifier) != 0)
            {
                button |= heldButton;
            }
        }

        return button;
    }

    /// <summary>Lets Y on a controller complete or reopen the selected task, and close the window when held.</summary>
    private void HandleControllerButton(UiDraw ui)
    {
        // Claiming Y in every frame keeps Kiln from also activating the selected control, which could be the delete one.
        var wasPressed = ui.KeyPressed(UiKey.GamepadY, claim: true);

        switch (controllerButton.Update(wasPressed, IsControllerButtonDown(), Environment.TickCount64))
        {
            case TapOrHoldResult.Tap:
                toggleFocusedTask?.Invoke();
                break;
            case TapOrHoldResult.Hold:
                CloseWindowLayout();
                break;
        }
    }

    private static bool IsControllerButtonDown()
    {
        for (var controller = 0; controller < PadInput.Controllers; controller++)
        {
            if (PadInput.Read(controller).IsDown(PadButtons.Y))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Keeps the window readable on large screens and completely visible on small ones.</summary>
    private void ApplySizeFactor(UiDraw ui)
    {
        var uiScale = ui.Scale / window.ContentScale;
        var wantedFactor = ParchmentStyle.CalculateSizeFactor(ui.Height, uiScale);
        var shownWidth = ui.WindowRect.Width;

        if (MathF.Abs(wantedFactor - requestedSizeFactor) >= 0.01f)
        {
            requestedSizeFactor = wantedFactor;
            resizeAttempts = 0;
        }

        // Kiln applies a size once. It is requested again a few times in case something else restored an older size.
        var tickCount = Environment.TickCount64;

        if (MathF.Abs(shownWidth - (ParchmentStyle.WindowWidth * uiScale * wantedFactor)) > 2
            && resizeAttempts < MaximumResizeAttempts
            && (resizeAttempts == 0 || tickCount - lastResizeTickCount >= ResizeRetryMilliseconds))
        {
            resizeAttempts++;
            lastResizeTickCount = tickCount;
            window.Resize(ParchmentStyle.WindowWidth * wantedFactor, ParchmentStyle.WindowHeight * wantedFactor);

            if (isFirstOpening)
            {
                // Resizing keeps the upper left corner in place, which would push the window out of the centre.
                CenterWindow();
            }
        }

        var contentFactor = ParchmentStyle.CalculateContentFactor(shownWidth, uiScale, wantedFactor);

        if (MathF.Abs(contentFactor - window.ContentScale) >= 0.01f)
        {
            // Takes effect in the next frame.
            window.ContentScale = contentFactor;
        }
    }

    private void DrawContents(UiDraw ui)
    {
        DrawHeader(ui);

        if (!loadResult.CanRestore)
        {
            ui.TextWrapped(Text("storage.unavailable"));
            ui.Spacing();

            if (ui.Button(Text("button.close")))
            {
                CloseWindowLayout();
            }

            return;
        }

        if (UsesServerTasks)
        {
            if (IsCreatingInlineLocalTask)
            {
                CancelInlineTaskCreation();
            }

            DrawServerTasks(ui);
            return;
        }

        if (IsCreatingInlineServerTask)
        {
            CancelInlineTaskCreation();
        }

        DrawActionError(ui, actionError ?? sharedRecipes.LastError);
        DrawBorderlessTaskList(ui, "task-list", DrawTaskLists);
    }

    /// <summary>Draws the title, version, and close control that replace Kiln's title bar.</summary>
    private void DrawHeader(UiDraw ui)
    {
        var start = ui.Cursor;
        var controlWidth = CreateControlWidth * ui.Scale;

        using (ui.FontSize(TitleTextSize * window.ContentScale))
        using (parchment.HeadingFont(ui, Text("window.title")))
        {
            ui.Text(Text("window.title"));
        }

        var title = ui.LastItem;
        var nextLineY = ui.Cursor.Y;

        using (ui.FontSize(NoteTextSize * window.ContentScale))
        {
            var noteHeight = ui.MeasureText(versionNote).Height;
            ui.SetCursor(start.X + title.Width + (10 * ui.Scale), start.Y + ((title.Height - noteHeight) * 0.7f));
            ui.TextDisabled(versionNote);
        }

        ui.SetCursor(start.X + MathF.Max(0, start.AvailWidth - controlWidth), start.Y);

        if (ParchmentStyle.InkButton(ui, "x##close-window", controlWidth, controlWidth))
        {
            CloseWindowLayout();
        }

        ParchmentStyle.Tooltip(ui, Text("button.close"));
        ui.SetCursor(start.X, nextLineY + (4 * ui.Scale));
    }

    /// <summary>Draws a collapsible section heading. Its line end stays free for the separate create control.</summary>
    private bool DrawSectionHeading(UiDraw ui, string label)
    {
        using (ui.FontSize(HeadingTextSize * window.ContentScale))
        using (parchment.HeadingFont(ui, label))
        {
            var isOpen = ui.TreeNode(label);
            headingItem = ui.LastItem;
            return isOpen;
        }
    }

    /// <summary>Returns the tasks that the filter shows.</summary>
    private IReadOnlyList<T> ApplyFilter<T>(IReadOnlyList<T> tasks, Func<T, bool> isShown) =>
        filter.IsActive ? tasks.Where(isShown).ToList() : tasks;

    /// <summary>Writes beside a section heading how many of its tasks the filter hides.</summary>
    private void DrawHiddenCount(UiDraw ui, UiCursor sectionStart, int hiddenCount)
    {
        if (hiddenCount == 0)
        {
            return;
        }

        var nextItem = ui.Cursor;

        using (ui.FontSize(NoteTextSize * window.ContentScale))
        {
            var note = $"{hiddenCount} {Text("list.hidden")}";
            var size = ui.MeasureText(note);
            var availableWidth = sectionStart.AvailWidth - ((CreateControlWidth + 6) * ui.Scale);
            var offset = getHudHint is null
                ? headingItem.Width
                : GetSectionEyeOffset(ui, sectionStart) + ((SectionEyeWidth + 4) * ui.Scale);

            if (offset + size.Width > availableWidth)
            {
                // Some languages have long headings. The number alone still shows that something is hidden.
                note = $"({hiddenCount})";
                size = ui.MeasureText(note);
            }

            var largestX = availableWidth - size.Width;
            ui.SetCursor(
                sectionStart.X + MathF.Max(0, MathF.Min(offset, largestX)),
                sectionStart.Y + ((headingItem.Height - size.Height) * 0.7f));
            ui.TextDisabled(note);
        }

        ui.SetCursor(nextItem.X, nextItem.Y);
    }

    /// <summary>
    /// Draws the eye behind a section heading. It shows or hides the section on the HUD without changing its entries' pins.
    /// </summary>
    private void DrawSectionEye(UiDraw ui, UiCursor sectionStart, HudSection section)
    {
        if (getHudHint is null)
        {
            return;
        }

        var nextItem = ui.Cursor;
        var isShown = settings.HudSections.Contains(section);
        ui.SetCursor(sectionStart.X + GetSectionEyeOffset(ui, sectionStart), sectionStart.Y);

        if (parchment.EyeButton(ui, $"##eye-{section}", SectionEyeWidth * ui.Scale, headingItem.Height, isShown, eyeMotions[section]))
        {
            settings.ToggleHudSection(section);
        }

        ParchmentStyle.Tooltip(ui, Text(isShown ? "button.hideSection" : "button.showSection"));
        ui.SetCursor(nextItem.X, nextItem.Y);
    }

    /// <summary>Returns where the eye begins: behind the heading, but never over the create control.</summary>
    private float GetSectionEyeOffset(UiDraw ui, UiCursor sectionStart) => MathF.Max(0, MathF.Min(
        headingItem.Width,
        sectionStart.AvailWidth - ((SectionEyeWidth + CreateControlWidth) * ui.Scale)));

    private static bool DrawCreateControl(UiDraw ui, string id, float sectionStartX, float sectionWidth)
    {
        var width = CreateControlWidth * ui.Scale;
        ui.SameLine(sectionStartX + MathF.Max(0, sectionWidth - width));
        return ParchmentStyle.InkButton(ui, $"+##{id}", width, 0);
    }

    private void DrawTaskLists(UiDraw ui)
    {
        if (settings.EnabledSections.Contains(HudSection.Personal))
        {
            DrawTaskListSection(ui, Text("list.personalTasks"), displayedTasks, isWorld: false);
            ui.Spacing();
        }

        if (!worldTasks.View.IsAvailable || !settings.EnabledSections.Contains(HudSection.World))
        {
            return;
        }

        // Those that the player shared stand among the own ones. An empty section would only take up space.
        if (GetOtherWorldTasks(displayedTasks, worldTasks.View.Tasks) is { Count: > 0 } others)
        {
            DrawTaskListSection(ui, Text("list.worldTasks"), others, isWorld: true);
        }
    }

    private void DrawServerTasks(UiDraw ui)
    {
        selectedTaskId = null;

        if (ShowsAnyTasks)
        {
            DrawServerTaskStatus(ui);
            ui.Separator();
        }

        // A local error means that nothing was sent. Otherwise the server's own refusal is the relevant message.
        DrawActionError(ui, actionError ?? serverTaskActions.LastError ?? sharedRecipes.LastError);
        DrawBorderlessTaskList(ui, "server-task-list", DrawServerTaskLists);
    }

    /// <summary>
    /// Draws a scrollable task list without the nested child-panel frame or inset padding.
    /// </summary>
    /// <remarks>
    /// The child region remains necessary for scrolling long task lists. Its visual frame is deliberately removed so
    /// task rows use the primary window's available width and align with its content edge.
    /// </remarks>
    private void DrawBorderlessTaskList(UiDraw ui, string id, Action<UiDraw> drawContents)
    {
        using (ui.PushColor(UiColorSlot.ChildBg, ParchmentStyle.Transparent))
        using (ui.PushVar(UiStyleVar.WindowPadding, 0, 0))
        using (ui.PushVar(UiStyleVar.ChildBorderSize, 0, 0))
        {
            if (ui.BeginChild(id, 0, MathF.Max(1, ui.Cursor.AvailHeight - (LegendHeight * ui.Scale))))
            {
                if (settings.EnabledSections.Count == 0)
                {
                    ui.TextWrapped(Text("list.everythingOff"));
                }

                if (ShowsAnyTasks)
                {
                    drawContents(ui);
                }

                DrawRecipeSections(ui);

                // The last row ends by moving the cursor. Dear ImGui needs an element after that to measure the list.
                ui.Spacing();
            }

            ui.EndChild();
        }

        DrawFooter(ui);
    }

    /// <summary>
    /// Draws the priorities, which explain the marks and filter the list, and the switches at the bottom of the sheet.
    /// </summary>
    private void DrawFooter(UiDraw ui)
    {
        using (ui.FontSize(NoteTextSize * window.ContentScale))
        {
            var start = ui.Cursor;
            var x = start.X;

            TaskPriority[] priorities = settings.UsesPriorities && ShowsAnyTasks ? [TaskPriority.Low, TaskPriority.Normal, TaskPriority.High] : [];

            foreach (var priority in priorities)
            {
                ui.SetCursor(x, start.Y);
                x += DrawPriorityFilter(ui, priority) + (6 * ui.Scale);
            }

            var end = start.X + start.AvailWidth;

            if (getHudHint is not null)
            {
                end = DrawSwitch(ui, "hud", end, start.Y, Text("hud.switch"), settings.IsHudEnabled, settings.ToggleHud, getHudHint())
                    - (12 * ui.Scale);
            }

            DrawSwitch(
                ui,
                "open-only",
                end,
                start.Y,
                Text("filter.openOnly"),
                settings.ShowsOpenTasksOnly,
                settings.ToggleOpenTasksOnly,
                Text("filter.openOnlyHint"));
        }
    }

    /// <summary>Draws one priority of the footer at the cursor and returns its width.</summary>
    private float DrawPriorityFilter(UiDraw ui, TaskPriority priority)
    {
        var start = ui.Cursor;
        var label = PriorityText(priority);
        var labelSize = ui.MeasureText(label);
        var padding = 6 * ui.Scale;
        var labelOffset = padding + PriorityMarksWidth(ui) + (6 * ui.Scale);
        var width = labelOffset + labelSize.Width + padding;
        var height = labelSize.Height + (8 * ui.Scale);

        if (ParchmentStyle.InkButton(ui, $"##filter-{priority}", width, height))
        {
            filter.Toggle(priority);
        }

        ParchmentStyle.Tooltip(ui, Text("filter.priorityHint"));
        var isChosen = filter.IsChosen(priority);

        if (isChosen)
        {
            // Dark and slightly transparent like the HUD, which also needs the HUD's brighter colours.
            ui.DrawRect(
                UiLayer.Window,
                start.ScreenX,
                start.ScreenY,
                start.ScreenX + width,
                start.ScreenY + height,
                new Color(18, 14, 10, 195),
                5 * ui.Scale);
        }

        DrawPriorityMarks(
            ui,
            start.ScreenX + padding,
            start.ScreenY + ((height - (PriorityMarkSize * ui.Scale)) / 2),
            priority,
            isChosen);
        ui.SetCursor(start.X + labelOffset, start.Y + (4 * ui.Scale));
        ui.Text(isChosen ? PriorityColorOnDark(priority) : PriorityColor(priority), label);
        return width;
    }

    /// <summary>Draws a checkbox with a label that ends at a given position, and returns where it starts.</summary>
    private float DrawSwitch(
        UiDraw ui,
        string id,
        float endX,
        float y,
        string label,
        bool isOn,
        Action toggle,
        string hint)
    {
        var labelSize = ui.MeasureText(label);
        var startX = endX - labelSize.Width - (31 * ui.Scale);
        ui.SetCursor(startX, y);

        if (parchment.Checkbox(ui, $"##switch-{id}", labelSize.Height + (8 * ui.Scale), ref isOn))
        {
            toggle();
        }

        var labelStart = ui.Cursor;
        ui.SetCursor(labelStart.X, y + (4 * ui.Scale));
        ui.Text(label);
        ParchmentStyle.Tooltip(ui, hint);
        return startX;
    }

    private void DrawServerTaskStatus(UiDraw ui)
    {
        if (serverTaskSnapshots.View.IsAvailable)
        {
            ui.Text(Text("server.connected"));

            if (!serverTaskActions.IsAvailable)
            {
                ui.TextDisabled(Text("server.actionsUnavailable"));
            }

            return;
        }

        if (serverTaskSnapshots.State == ServerTaskSnapshotState.AwaitingReply
            || serverCapabilities.State == ServerCapabilityState.AwaitingReply)
        {
            ui.TextDisabled(Text("server.loading"));
            return;
        }

        ui.TextDisabled(Text("server.unavailable"));
    }

    private void DrawServerTaskLists(UiDraw ui)
    {
        var snapshot = serverTaskSnapshots.View;

        if (!snapshot.IsAvailable)
        {
            ui.TextDisabled(Text("server.noTasksAvailable"));
            return;
        }

        var showedSection = false;

        if (snapshot.Personal.IsAvailable && settings.EnabledSections.Contains(HudSection.Personal))
        {
            DrawServerTaskListSection(ui, Text("list.serverPersonalTasks"), GetOwnServerTasks(snapshot), isShared: false);
            showedSection = true;
        }

        if (snapshot.Shared.IsAvailable && ShowsSharedTasks && GetOtherSharedTasks(snapshot) is { Count: > 0 } others)
        {
            if (showedSection)
            {
                ui.Spacing();
            }

            DrawServerTaskListSection(ui, Text("list.sharedServerTasks"), others, isShared: true);
            showedSection = true;
        }

        if (!showedSection)
        {
            ui.TextDisabled(Text("server.noTasksAvailable"));
        }
    }

    private void DrawServerTaskListSection(
        UiDraw ui,
        string heading,
        IReadOnlyList<ServerTaskSnapshotTask> tasks,
        bool isShared)
    {
        var allTasks = tasks;
        var allTaskCount = tasks.Count;
        tasks = ApplyFilter(
            tasks,
            task => filter.Shows(task.Id, task.Title, task.Priority, task.Status == EmberTaskStatus.Completed));

        if (isShared ? !serverSharedTasksInitialStateApplied : !serverPersonalTasksInitialStateApplied)
        {
            ui.SetNextItemOpen(true);

            if (isShared)
            {
                serverSharedTasksInitialStateApplied = true;
            }
            else
            {
                serverPersonalTasksInitialStateApplied = true;
            }
        }

        if (!isShared && IsCreatingInlineServerTask)
        {
            ui.SetNextItemOpen(true);
        }

        var sectionStart = ui.Cursor;
        var isOpen = DrawSectionHeading(ui, $"{heading}##server-{(isShared ? "shared" : "personal")}-tasks");

        // Shared tasks come only from sharing an own one.
        if (!isShared && CanManageServerScope(isShared) && serverTaskActions.IsAvailable)
        {
            if (DrawCreateControl(ui, "new-server-personal-task", sectionStart.X, sectionStart.AvailWidth))
            {
                BeginInlineServerTaskCreation();
            }

            ParchmentStyle.Tooltip(ui, Text("button.new"));
        }

        DrawSectionEye(ui, sectionStart, isShared ? HudSection.World : HudSection.Personal);
        DrawHiddenCount(ui, sectionStart, allTaskCount - tasks.Count);

        if (!isOpen)
        {
            return;
        }

        ui.Separator();

        if (!isShared)
        {
            DrawInlineServerTaskCreation(ui);
        }

        if (tasks.Count == 0)
        {
            ui.TextDisabled(Text(allTaskCount == 0 ? "list.empty" : "list.allHidden"));
        }

        foreach (var task in tasks)
        {
            var rowStartX = ui.Cursor.X;
            var isSelected = selectedServerTaskId == task.Id && selectedServerTaskIsShared == isShared;
            isRowFocused = false;
            var isCompleted = task.Status == EmberTaskStatus.Completed;

            // Changes of an own task that is shared go to the shared one, which everyone sees.
            var ownShared = isShared ? null : FindShared(task, serverTaskSnapshots.View);
            var target = ownShared ?? task;
            var targetIsShared = isShared || ownShared is not null;
            var canComplete = CanCompleteServerScope(targetIsShared) && serverTaskActions.IsAvailable;
            var canDelete = isShared ? CanChangeShared(task) : CanManageServerScope(isShared: false) && serverTaskActions.IsAvailable;
            var canEdit = targetIsShared ? CanChangeShared(target) : canDelete;
            var share = isShared || isCompleted ? null : GetShareAction(task, ownShared);
            var hasPeople = share is not null || (ownShared is not null && !isCompleted);

            if (canComplete)
            {
                if (CompactCheckbox(ui, $"##server-completed-{task.Id}", ref isCompleted))
                {
                    QueueServerStatusChange(target, targetIsShared, isCompleted);
                }
            }

            var titleStart = ui.Cursor;

            if (IsEditingServerTask(task.Id, isShared))
            {
                DrawInlineServerTaskTitleEdit(ui, target, targetIsShared);
                continue;
            }

            var interaction = DrawTaskSelectable(
                ui,
                task.Title,
                $"##server-{task.Id}",
                rowStartX,
                isSelected,
                isCompleted,
                GetOwnTaskControlsWidth(hasPeople) * ui.Scale);

            var rowEndY = ui.Cursor.Y;

            if (hasPeople)
            {
                DrawTaskShareControl(ui, titleStart, task.Id, share, ownShared is not null, interaction.IsRowHovered);
            }

            DrawPinControl(ui, titleStart, task.Id, isCompleted, isShared ? HudSection.World : HudSection.Personal, interaction.IsRowHovered);
            ui.SetCursor(rowStartX, rowEndY);

            if (canEdit && settings.UsesPriorities)
            {
                PlaceRowControl(ui, titleStart, PriorityControlWidth + DeleteControlWidth);
                DrawPriorityCycleControl(ui, $"server-{task.Id}", task.Priority, () => QueueServerPriorityChange(target, targetIsShared));
            }

            if (canDelete)
            {
                ui.SetCursor(titleStart.X + MathF.Max(0, titleStart.AvailWidth - (DeleteControlWidth * ui.Scale)), titleStart.Y);
                DrawDeleteControl(ui, $"server-{task.Id}", interaction.IsRowHovered, () =>
                {
                    QueueServerDelete(task, isShared);

                    if (ownShared is not null && CanChangeShared(ownShared))
                    {
                        QueueServerDelete(ownShared, isShared: true);
                    }
                });
            }

            ui.SetCursor(rowStartX, rowEndY);

            if (isRowFocused && canComplete)
            {
                toggleFocusedTask = () =>
                    QueueServerStatusChange(target, targetIsShared, task.Status != EmberTaskStatus.Completed);
            }

            if (interaction.MouseClicked && IsTaskTitleDoubleClick($"server:{isShared}:{task.Id}"))
            {
                if (canEdit)
                {
                    BeginServerTaskTitleEdit(task, isShared);
                }
            }
            else if (interaction.Activated)
            {
                SelectServerTask(task, isShared);
            }
        }

        if (!isShared && CanManageServerScope(isShared: false) && serverTaskActions.IsAvailable)
        {
            DrawRemoveCompleted(ui, allTasks.Count(task => task.Status == EmberTaskStatus.Completed), () => RemoveCompletedServerTasks(allTasks));
        }

        ui.TreePop();
    }

    private void DrawTaskListSection(UiDraw ui, string heading, IReadOnlyList<EmberTask> tasks, bool isWorld)
    {
        var allTasks = tasks;
        var allTaskCount = tasks.Count;
        tasks = ApplyFilter(
            tasks,
            task => filter.Shows(task.Id.Value, task.Title, task.Priority, task.Status == EmberTaskStatus.Completed));

        if (isWorld ? !worldTasksInitialStateApplied : !personalTasksInitialStateApplied)
        {
            ui.SetNextItemOpen(true);

            if (isWorld)
            {
                worldTasksInitialStateApplied = true;
            }
            else
            {
                personalTasksInitialStateApplied = true;
            }
        }

        if (!isWorld && IsCreatingInlineLocalTask)
        {
            ui.SetNextItemOpen(true);
        }

        var sectionStart = ui.Cursor;
        var isOpen = DrawSectionHeading(ui, $"{heading}##{(isWorld ? "world" : "personal")}-tasks");

        // World tasks come only from sharing an own one.
        if (!isWorld)
        {
            if (DrawCreateControl(ui, "new-personal-task", sectionStart.X, sectionStart.AvailWidth))
            {
                BeginInlineLocalTaskCreation();
            }

            ParchmentStyle.Tooltip(ui, Text("button.new"));
        }

        DrawSectionEye(ui, sectionStart, isWorld ? HudSection.World : HudSection.Personal);
        DrawHiddenCount(ui, sectionStart, allTaskCount - tasks.Count);

        if (isOpen)
        {
            ui.Separator();

            if (!isWorld)
            {
                DrawInlineLocalTaskCreation(ui);
            }

            if (tasks.Count == 0)
            {
                ui.TextDisabled(Text(allTaskCount == 0 ? "list.empty" : "list.allHidden"));
            }
            else
            {
                foreach (var task in tasks)
                {
                    var rowStartX = ui.Cursor.X;
                    var isSelected = selectedTaskId == task.Id && selectedTaskIsWorld == isWorld;
                    isRowFocused = false;
                    var isCompleted = task.Status == EmberTaskStatus.Completed;

                    // Changes of an own task that is shared go to the shared one, which everyone sees.
                    var ownShared = isWorld ? null : FindShared(task);
                    var targetId = (ownShared ?? task).Id;
                    var targetIsWorld = isWorld || ownShared is not null;
                    var share = isWorld || isCompleted ? null : GetShareAction(task, ownShared);

                    if (CompactCheckbox(ui, $"##completed-{task.Id}", ref isCompleted))
                    {
                        QueueCompletionChange(targetId, targetIsWorld, isCompleted);
                    }

                    var titleStart = ui.Cursor;

                    if (IsEditingLocalTask(task.Id, isWorld))
                    {
                        DrawInlineLocalTaskTitleEdit(ui, task, targetId, targetIsWorld);
                        continue;
                    }

                    var interaction = DrawTaskSelectable(
                        ui,
                        task.Title,
                        $"##{task.Id}",
                        rowStartX,
                        isSelected,
                        isCompleted,
                        GetOwnTaskControlsWidth(hasPeople: share is not null) * ui.Scale);

                    var rowEndY = ui.Cursor.Y;

                    if (share is not null)
                    {
                        DrawTaskShareControl(ui, titleStart, task.Id.Value, share, ownShared is not null, interaction.IsRowHovered);
                    }

                    DrawPinControl(ui, titleStart, task.Id.Value, isCompleted, isWorld ? HudSection.World : HudSection.Personal, interaction.IsRowHovered);

                    if (settings.UsesPriorities)
                    {
                        PlaceRowControl(ui, titleStart, PriorityControlWidth + DeleteControlWidth);
                        DrawPriorityCycleControl(ui, $"local-{task.Id}", task.Priority, () => QueueLocalPriorityChange(targetId, task.Priority, targetIsWorld));
                    }

                    ui.SetCursor(titleStart.X + MathF.Max(0, titleStart.AvailWidth - (DeleteControlWidth * ui.Scale)), titleStart.Y);
                    DrawDeleteControl(ui, $"local-{task.Id}", interaction.IsRowHovered, () =>
                    {
                        QueueLocalDelete(task.Id, isWorld);

                        if (ownShared is not null)
                        {
                            QueueLocalDelete(ownShared.Id, isWorld: true);
                        }
                    });
                    ui.SetCursor(rowStartX, rowEndY);

                    if (isRowFocused)
                    {
                        toggleFocusedTask = () =>
                            QueueCompletionChange(targetId, targetIsWorld, task.Status != EmberTaskStatus.Completed);
                    }

                    if (interaction.MouseClicked && IsTaskTitleDoubleClick($"local:{isWorld}:{task.Id}"))
                    {
                        BeginLocalTaskTitleEdit(task, isWorld);
                    }
                    else if (interaction.Activated)
                    {
                        SelectTask(task, isWorld);
                    }
                }
            }

            if (!isWorld)
            {
                DrawRemoveCompleted(ui, allTasks.Count(task => task.Status == EmberTaskStatus.Completed), () => RemoveCompletedLocalTasks(allTasks));
            }

            ui.TreePop();
        }
    }

    private void DrawInlineLocalTaskCreation(UiDraw ui)
    {
        if (!IsCreatingInlineLocalTask)
        {
            return;
        }

        DrawInlineTaskTitleField(
            ui,
            "##inline-personal-task",
            ref inlineTaskTitle,
            ref focusInlineTaskTitle,
            () =>
        {
            filter.ExpectNewTask(inlineTaskTitle);
            CreateLocalTask(new TaskDraft(inlineTaskTitle, null, TaskCategories.Other, TaskDraft.DefaultPriority));
            CancelInlineTaskCreation();
        },
            CancelInlineTaskCreation,
            commitOnFocusLoss: false,
            Text("editor.inlineTitleHint"));
    }

    private void DrawInlineServerTaskCreation(UiDraw ui)
    {
        if (!IsCreatingInlineServerTask)
        {
            return;
        }

        DrawInlineTaskTitleField(
            ui,
            "##inline-server-personal-task",
            ref inlineTaskTitle,
            ref focusInlineTaskTitle,
            () =>
        {
            filter.ExpectNewTask(inlineTaskTitle);
            ExpectNewServerTaskToPin(inlineTaskTitle);
            QueueServerAction(
                ServerTaskAction.Create,
                isShared: false,
                Guid.Empty,
                inlineTaskTitle,
                null,
                TaskCategories.Other.Value,
                TaskDraft.DefaultPriority);
            CancelInlineTaskCreation();
        },
            CancelInlineTaskCreation,
            commitOnFocusLoss: false,
            Text("editor.inlineTitleHint"));
    }

    private void DrawInlineTaskTitleField(
        UiDraw ui,
        string id,
        ref string value,
        ref bool requestFocus,
        Action submit,
        Action cancel,
        bool commitOnFocusLoss,
        string tooltip,
        string? unchangedTitle = null)
    {
        if (requestFocus)
        {
            ui.FocusKeyboardHere(0);
            requestFocus = false;
        }

        using var titleFont = parchment.TextFont(ui, value);
        var submitted = ui.TextField(
                id,
                ref value,
                TaskModelValidation.MaximumTitleLength * 4,
                UiTextFieldFlags.EnterReturns,
                0,
                0);
        var field = ui.LastItem;
        ParchmentStyle.Tooltip(ui, tooltip);

        // The field allows longer input than a title may have. Such input stays open for correction instead of being
        // sent, refused, and lost.
        var isTooLong = TaskModelValidation.IsTitleTooLong(value, unchangedTitle);

        if (isTooLong)
        {
            using (ui.PushColor(UiColorSlot.Text, ParchmentStyle.ErrorInk))
            {
                ui.TextWrapped(
                    $"{Text("editor.titleTooLong")} {value.Trim().Length}/{TaskModelValidation.MaximumTitleLength}");
            }
        }

        if (submitted)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                cancel();
            }
            else if (isTooLong)
            {
                requestFocus = true;
            }
            else
            {
                submit();
            }
        }
        else if (field.Deactivated)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                cancel();
            }
            else if (commitOnFocusLoss && !isTooLong)
            {
                submit();
            }
        }
    }

    private void DrawInlineLocalTaskTitleEdit(UiDraw ui, EmberTask task, EmberTaskId targetId, bool targetIsWorld)
    {
        DrawInlineTaskTitleField(
            ui,
            $"##edit-{task.Id}",
            ref editingTaskTitle,
            ref focusEditingTaskTitle,
            () =>
            {
                var title = editingTaskTitle;
                QueueTaskAction(targetIsWorld, manager => manager.Rename(targetId, title, DateTimeOffset.UtcNow), CreateQuery());
                CancelTaskTitleEdit();
            },
            CancelTaskTitleEdit,
            commitOnFocusLoss: true,
            Text("editor.inlineEditHint"),
            task.Title);
    }

    private void DrawInlineServerTaskTitleEdit(UiDraw ui, ServerTaskSnapshotTask task, bool isShared)
    {
        DrawInlineTaskTitleField(
            ui,
            $"##edit-server-{(isShared ? "shared" : "personal")}-{task.Id}",
            ref editingTaskTitle,
            ref focusEditingTaskTitle,
            () =>
            {
                QueueServerAction(
                    ServerTaskAction.Edit,
                    isShared,
                    task.Id,
                    editingTaskTitle,
                    task.Description,
                    task.CategoryId,
                    task.Priority,
                    ServerTaskEditedField.Title);
                CancelTaskTitleEdit();
            },
            CancelTaskTitleEdit,
            commitOnFocusLoss: true,
            Text("editor.inlineEditHint"),
            task.Title);
    }

    private void QueueComplete(EmberTaskId id, bool isWorld)
    {
        var query = CreateQuery();

        QueueTaskAction(isWorld, manager => manager.Complete(id, DateTimeOffset.UtcNow), query);
    }

    private void QueueReopen(EmberTaskId id, bool isWorld)
    {
        var query = CreateQuery();

        QueueTaskAction(isWorld, manager => manager.Reopen(id, DateTimeOffset.UtcNow), query);
    }

    private void QueueCompletionChange(EmberTaskId id, bool isWorld, bool isCompleted)
    {
        if (isCompleted)
        {
            QueueComplete(id, isWorld);
            return;
        }

        QueueReopen(id, isWorld);
    }

    private void QueueServerStatusChange(ServerTaskSnapshotTask task, bool isShared, bool isCompleted)
    {
        var action = isCompleted ? ServerTaskAction.Complete : ServerTaskAction.Reopen;
        QueueServerAction(action, isShared, task.Id, null, null, null, TaskPriority.Normal);
    }

    private void QueueLocalPriorityChange(EmberTaskId id, TaskPriority current, bool isWorld)
    {
        var priority = NextPriority(current);
        QueueTaskAction(isWorld, manager => manager.ChangePriority(id, priority, DateTimeOffset.UtcNow), CreateQuery());
    }

    private void QueueServerPriorityChange(ServerTaskSnapshotTask task, bool isShared)
    {
        QueueServerAction(
            ServerTaskAction.Edit,
            isShared,
            task.Id,
            task.Title,
            task.Description,
            task.CategoryId,
            NextPriority(task.Priority),
            ServerTaskEditedField.Priority);
    }

    private void QueueLocalDelete(EmberTaskId id, bool isWorld)
    {
        QueueTaskAction(isWorld, manager => manager.Delete(id), CreateQuery());
    }

    private void QueueServerDelete(ServerTaskSnapshotTask task, bool isShared)
    {
        QueueServerAction(ServerTaskAction.Delete, isShared, task.Id, null, null, null, TaskPriority.Normal);
    }

    private void QueueServerAction(
        ServerTaskAction action,
        bool isShared,
        Guid taskId,
        string? taskTitle,
        string? taskDescription,
        string? taskCategoryId,
        TaskPriority taskPriority,
        ServerTaskEditedField editedField = ServerTaskEditedField.All)
    {
        var request = new ServerTaskActionRequest(
            "1",
            Guid.NewGuid(),
            isShared ? ServerTaskScope.Shared : ServerTaskScope.Personal,
            action,
            taskId,
            taskTitle,
            taskDescription,
            taskCategoryId,
            taskPriority,
            editedField);

        if (!serverTaskActions.TrySend(request))
        {
            actionError = Text("server.actionsUnavailable");
            return;
        }

        actionError = null;
    }

    private void QueueTaskAction(bool isWorld, Action<TaskManager> operation, TaskQuery query)
    {
        if (isWorld)
        {
            // The operation runs later on the server tick, so its result has to be handed back to the window.
            postToServer(() => actionError = RefusalText(worldTasks.Apply(operation, query)));
            return;
        }

        Client.Post(() => RunLocalTaskAction(() => operation(taskManager), query));
    }

    private void RunLocalTaskAction(Action action, TaskQuery query)
    {
        var previousTasks = taskManager.Snapshot();

        try
        {
            action();
            actionError = null;
            RefreshDisplayedTasks(query);
        }
        catch (Exception exception)
        {
            taskManager.ReplaceAll(previousTasks);
            actionError = RefusalText(TaskOperationResult.FromException(exception));
        }
    }

    /// <summary>Returns the localized reason for a refusal, or null after a success.</summary>
    private string? RefusalText(TaskOperationResult result) =>
        result.TextKey is { } key ? Text(key) : null;

    private void RefreshDisplayedTasks(TaskQuery query)
    {
        displayedTasks = taskManager.Query(query);
    }

    private void SelectTask(EmberTask task, bool isWorld)
    {
        selectedTaskId = task.Id;
        selectedTaskIsWorld = isWorld;
        selectedServerTaskId = null;
        actionError = null;
    }

    private void SelectServerTask(ServerTaskSnapshotTask task, bool isShared)
    {
        selectedServerTaskId = task.Id;
        selectedServerTaskIsShared = isShared;
        selectedTaskId = null;
        actionError = null;
        serverTaskActions.ClearLastError();
    }

    private void BeginLocalTaskTitleEdit(EmberTask task, bool isWorld)
    {
        CancelInlineTaskCreation();
        editingTaskId = task.Id;
        editingTaskIsWorld = isWorld;
        editingServerTaskId = null;
        editingTaskTitle = task.Title;
        focusEditingTaskTitle = true;
        actionError = null;
    }

    private void BeginServerTaskTitleEdit(ServerTaskSnapshotTask task, bool isShared)
    {
        CancelInlineTaskCreation();
        editingTaskId = null;
        editingServerTaskId = task.Id;
        editingServerTaskIsShared = isShared;
        editingTaskTitle = task.Title;
        focusEditingTaskTitle = true;
        actionError = null;
    }

    private void CancelTaskTitleEdit()
    {
        editingTaskId = null;
        editingTaskIsWorld = false;
        editingServerTaskId = null;
        editingServerTaskIsShared = false;
        editingTaskTitle = string.Empty;
        focusEditingTaskTitle = false;
    }

    private bool IsEditingTaskTitle => editingTaskId.HasValue || editingServerTaskId.HasValue;

    private bool IsEditingLocalTask(EmberTaskId taskId, bool isWorld) =>
        editingTaskId == taskId && editingTaskIsWorld == isWorld;

    private bool IsEditingServerTask(Guid taskId, bool isShared) =>
        editingServerTaskId == taskId && editingServerTaskIsShared == isShared;

    private bool IsTaskTitleDoubleClick(string taskKey)
    {
        var tickCount = Environment.TickCount64;
        var isDoubleClick = string.Equals(lastClickedTaskKey, taskKey, StringComparison.Ordinal)
            && tickCount - lastTaskTitleClickTickCount <= TaskTitleDoubleClickWindowMilliseconds;

        lastClickedTaskKey = isDoubleClick ? null : taskKey;
        lastTaskTitleClickTickCount = isDoubleClick ? 0 : tickCount;
        return isDoubleClick;
    }

    private void BeginInlineLocalTaskCreation()
    {
        inlineTaskCreationActive = true;
        inlineTaskIsOnServer = false;
        inlineTaskTitle = string.Empty;
        focusInlineTaskTitle = true;
        actionError = null;
    }

    private void BeginInlineServerTaskCreation()
    {
        inlineTaskCreationActive = true;
        inlineTaskIsOnServer = true;
        inlineTaskTitle = string.Empty;
        focusInlineTaskTitle = true;
        actionError = null;
    }

    private void CancelInlineTaskCreation()
    {
        inlineTaskCreationActive = false;
        inlineTaskIsOnServer = false;
        inlineTaskTitle = string.Empty;
        focusInlineTaskTitle = false;
    }

    private bool IsCreatingInlineLocalTask => inlineTaskCreationActive && !inlineTaskIsOnServer;

    private bool IsCreatingInlineServerTask => inlineTaskCreationActive && inlineTaskIsOnServer;

    /// <summary>Names the key again after the game's language changed. The player's own key choice is kept.</summary>
    public void RefreshKeyName()
    {
        // Kiln takes the name only when a binding is registered.
        openBinding.Dispose();
        openBinding = RegisterOpenBinding();
        craftsModifier.Dispose();
        craftsModifier = RegisterCraftsModifier();
    }

    private KeyBinding RegisterOpenBinding()
    {
        // Both sticks pressed: the game itself does not use this combination. The left one still reaches the game, where it
        // sprints or sneaks. LB would block, or remove a building piece, and RB would open the quick item wheel.
        return KeyBindings.RegisterSlots(
            "ember-tasks.open-local-tasks",
            "F8",
            new Dictionary<string, string> { ["controller"] = "Pad:LS+RS" },
            ToggleWindowLayout,
            Text("key.openTasks"),
            Text("key.category"));
    }

    private void ToggleWindowLayout()
    {
        if (window.Open)
        {
            CloseWindowLayout();
            return;
        }

        // The next frame checks the size again, with a fresh set of attempts.
        resizeAttempts = 0;
        restartFilter = true;

        if (isFirstOpening)
        {
            CenterWindow();
        }

        window.Show();
    }

    private void CenterWindow() => window.MoveTo(0.5f, 0.5f);

    private void CloseWindowLayout()
    {
        CancelInlineTaskCreation();
        CancelTaskTitleEdit();
        controllerButton.Reset();
        closeCombination.Reset();
        isFirstOpening = false;
        removalConfirmation.Reset();
        isSelectingWithKeyboard = false;
        window.Hide();
    }

    private TaskQuery CreateQuery()
    {
        return new TaskQuery();
    }

    private bool UsesServerTasks => Client.IsRemote
        && (serverCapabilities.State != ServerCapabilityState.NoCompatibleServer
            || serverTaskSnapshots.State != ServerTaskSnapshotState.NoCompatibleServer);

    private bool CanManageServerScope(bool isShared)
    {
        var capabilities = serverCapabilities.ServerCapabilities;
        return isShared ? capabilities?.ManageSharedTasks == true : capabilities?.PersonalTasks == true;
    }

    private bool CanCompleteServerScope(bool isShared)
    {
        var capabilities = serverCapabilities.ServerCapabilities;
        return isShared
            ? capabilities?.CompleteSharedTasks == true
            : capabilities?.PersonalTasks == true;
    }

    private string PriorityText(TaskPriority priority) => Text($"priority.{priority.ToString().ToLowerInvariant()}");

    /// <summary>Gets the priority colours brightened for a dark background.</summary>
    private static Color PriorityColorOnDark(TaskPriority priority) => priority switch
    {
        TaskPriority.High => new Color(240, 96, 76),
        TaskPriority.Normal => new Color(240, 172, 64),
        _ => new Color(122, 180, 224)
    };

    /// <summary>Gets the priority colours for the parchment, also used on the HUD.</summary>
    internal static Color PriorityColor(TaskPriority priority) => priority switch
    {
        TaskPriority.High => new Color(163, 28, 18),
        TaskPriority.Normal => new Color(176, 98, 0),
        _ => new Color(38, 84, 124)
    };

    /// <summary>Gets the parchment appearance, which the HUD shares because Kiln limits the number of fonts.</summary>
    internal ParchmentStyle Parchment => parchment;

    /// <summary>The number of filled marks, so that priorities can be told apart without colour.</summary>
    internal static int PriorityMarkCount(TaskPriority priority) => priority switch
    {
        TaskPriority.High => 3,
        TaskPriority.Normal => 2,
        _ => 1
    };

    private TaskRowInteraction DrawTaskSelectable(
        UiDraw ui,
        string title,
        string id,
        float rowStartX,
        bool isSelected,
        bool isCompleted,
        float reservedEndWidth,
        Color? openInk = null,
        string? tooltip = null)
    {
        var cursor = ui.Cursor;
        var horizontalPadding = 4 * ui.Scale;
        var verticalPadding = 4 * ui.Scale;
        var rowWidth = MathF.Max(1, cursor.AvailWidth - reservedEndWidth);
        var titleWidth = MathF.Max(1, rowWidth - (2 * horizontalPadding));

        // Measuring and drawing must use the same font.
        using var titleFont = parchment.TextFont(ui, title);
        var displayedTitleLines = TaskTitleLayout.Wrap(title, line => ui.MeasureText(line).Width <= titleWidth);
        var displayedTitle = string.Join("\n", displayedTitleLines);
        var wrappedTitleSize = ui.MeasureText(displayedTitle);
        var rowHeight = MathF.Max(cursor.LineHeight, wrappedTitleSize.Height + (verticalPadding * 2));
        var titleColor = isCompleted ? ParchmentStyle.FadedInk : openInk ?? ParchmentStyle.Ink;
        var wasSelected = ui.Selectable(
            id,
            isSelected,
            rowWidth,
            rowHeight,
            UiSelectableFlags.AllowOverlap | UiSelectableFlags.AllowDoubleClick);

        var selectableItem = ui.LastItem;

        if (tooltip is not null)
        {
            ParchmentStyle.Tooltip(ui, tooltip);
        }

        isRowFocused |= ParchmentStyle.IsSelectedByController(selectableItem);
        var isRowHovered = ui.Pointer is { } pointer
            && pointer.X >= selectableItem.MinX
            && pointer.X < selectableItem.MaxX + reservedEndWidth
            && pointer.Y >= selectableItem.MinY
            && pointer.Y < selectableItem.MaxY;
        ui.SetCursor(cursor.X + horizontalPadding, cursor.Y + verticalPadding);

        using (ui.PushColor(UiColorSlot.Text, titleColor))
        {
            ui.Text(displayedTitle);
        }

        var titleItem = ui.LastItem;
        ui.SetCursor(rowStartX, cursor.Y + rowHeight);

        if (!isCompleted || !titleItem.Visible)
        {
            return new TaskRowInteraction(wasSelected, selectableItem.Clicked, isRowHovered);
        }

        var lineThickness = MathF.Max(1, ui.Scale);
        var lineHeight = MathF.Max(1, titleItem.MaxY - titleItem.MinY) / displayedTitleLines.Count;

        for (var lineIndex = 0; lineIndex < displayedTitleLines.Count; lineIndex++)
        {
            var lineWidth = ui.MeasureText(displayedTitleLines[lineIndex]).Width;
            var lineY = titleItem.MinY + (lineHeight * (lineIndex + 0.5f));
            ui.DrawRect(
                UiLayer.Window,
                titleItem.MinX,
                lineY,
                MathF.Min(titleItem.MinX + lineWidth, selectableItem.MaxX),
                lineY + lineThickness,
                titleColor);
        }

        return new TaskRowInteraction(wasSelected, selectableItem.Clicked, isRowHovered);
    }

    /// <summary>
    /// Draws the pin control. It needs no server permission because a pin only changes this player's own display.
    /// </summary>
    private void DrawPinControl(
        UiDraw ui,
        UiCursor titleStart,
        Guid taskId,
        bool isCompleted,
        HudSection section,
        bool isRowHovered)
    {
        // Completed tasks are not shown on the HUD. Their pin is kept in case they are reopened.
        if (isCompleted)
        {
            return;
        }

        PlaceRowControl(ui, titleStart, TaskControlsWidth);
        DrawHudPin(ui, taskId.ToString(), pins.IsPinned(taskId), section, isRowHovered, () => Client.Post(() => TogglePin(taskId)));
    }

    private void DrawHudPin(
        UiDraw ui,
        string id,
        bool isPinned,
        HudSection section,
        bool isRowHovered,
        Action toggle)
    {
        if (parchment.PinButton(
            ui,
            $"##pin-{id}",
            PinControlWidth * ui.Scale,
            ui.Cursor.FontSize + (8 * ui.Scale),
            isPinned,
            settings.HudSections.Contains(section),
            isRowHovered || isRowFocused))
        {
            toggle();
        }

        isRowFocused |= parchment.IsLastControlFocused;
        ParchmentStyle.Tooltip(ui, Text(isPinned ? "button.unpin" : "button.pin"));
    }

    private void TogglePin(Guid taskId)
    {
        try
        {
            pins.Toggle(taskId);
            actionError = null;
        }
        catch (TaskRefusedException exception)
        {
            actionError = RefusalText(TaskOperationResult.FromException(exception));
        }
    }

    private void DrawPriorityCycleControl(UiDraw ui, string taskKey, TaskPriority priority, Action cyclePriority)
    {
        if (ParchmentStyle.InkButton(
            ui,
            $"##priority-{taskKey}",
            PriorityControlWidth * ui.Scale,
            ui.Cursor.FontSize + (8 * ui.Scale)))
        {
            cyclePriority();
        }

        // Drawn marks do not depend on whether the game's font contains a suitable symbol.
        var control = ui.LastItem;
        isRowFocused |= ParchmentStyle.IsSelectedByController(control);
        DrawPriorityMarks(
            ui,
            control.MinX + ((control.Width - PriorityMarksWidth(ui)) / 2),
            control.MinY + ((control.Height - (PriorityMarkSize * ui.Scale)) / 2),
            priority);

        ParchmentStyle.Tooltip(ui, $"{Text("editor.priorityCycleHint")} {PriorityText(priority)}.");
    }

    private static float PriorityMarksWidth(UiDraw ui) => (PriorityMarkSize + (2 * PriorityMarkStep)) * ui.Scale;

    /// <summary>Draws three round marks at a screen position; the filled ones show the priority.</summary>
    private static void DrawPriorityMarks(
        UiDraw ui,
        float left,
        float top,
        TaskPriority priority,
        bool isOnDarkBackground = false)
    {
        var size = PriorityMarkSize * ui.Scale;
        var color = isOnDarkBackground ? PriorityColorOnDark(priority) : PriorityColor(priority);
        var emptyColor = isOnDarkBackground ? new Color(240, 231, 212, 110) : ParchmentStyle.FaintInk;

        for (var index = 0; index < 3; index++)
        {
            var isFilled = index < PriorityMarkCount(priority);
            var markLeft = left + (index * PriorityMarkStep * ui.Scale);
            ui.DrawRect(
                UiLayer.Window,
                markLeft,
                top,
                markLeft + size,
                top + size,
                isFilled ? color : emptyColor,
                size / 2,
                isFilled ? 0 : MathF.Max(1, ui.Scale));
        }
    }

    private void DrawDeleteControl(UiDraw ui, string taskKey, bool isRowHovered, Action deleteTask)
    {
        bool clicked;

        // The control stays faintly visible outside the hovered row, so it can still be found with a gamepad.
        using (ui.PushColor(UiColorSlot.Text, isRowHovered ? ParchmentStyle.Ink : ParchmentStyle.FaintInk))
        {
            clicked = ParchmentStyle.InkButton(
                ui,
                $"x##delete-{taskKey}",
                DeleteControlWidth * ui.Scale,
                ui.Cursor.FontSize + (8 * ui.Scale));
        }

        isRowFocused |= ParchmentStyle.IsSelectedByController(ui.LastItem);
        ParchmentStyle.Tooltip(ui, Text("button.delete"));

        if (!clicked)
        {
            return;
        }

        // Deleting has no confirmation, and the next row moves under the pointer. A double-click must not delete both.
        var tickCount = Environment.TickCount64;

        if (tickCount - lastDeleteTickCount < RepeatedDeleteGuardMilliseconds)
        {
            return;
        }

        lastDeleteTickCount = tickCount;
        deleteTask();
    }

    /// <summary>
    /// Draws an error above the list, because the fixed-height list can push content below it out of view.
    /// </summary>
    private static void DrawActionError(UiDraw ui, string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        using (ui.PushColor(UiColorSlot.Text, ParchmentStyle.ErrorInk))
        {
            ui.TextWrapped(message);
        }

        ui.Spacing();
    }

    private static TaskPriority NextPriority(TaskPriority priority) => priority switch
    {
        TaskPriority.Low => TaskPriority.Normal,
        TaskPriority.Normal => TaskPriority.High,
        _ => TaskPriority.Low
    };

    private readonly record struct TaskRowInteraction(bool Activated, bool MouseClicked, bool IsRowHovered);

    private bool CompactCheckbox(UiDraw ui, string label, ref bool value)
    {
        var clicked = parchment.Checkbox(ui, label, ui.Cursor.FontSize + (8 * ui.Scale), ref value);
        isRowFocused |= parchment.IsLastControlFocused;
        return clicked;
    }

    private string Text(string key) => text(key);
}
