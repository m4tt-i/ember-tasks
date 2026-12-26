using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using EmberTasks.Kiln.Networking;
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
internal sealed class LocalTasksWindow : IDisposable
{
    private const int TaskTitleLineCharacterLimit = 35;
    private const long TaskTitleDoubleClickWindowMilliseconds = 500;
    private const float PriorityControlWidth = 24;
    private const float DeleteControlWidth = 24;
    private const float RowControlsWidth = PriorityControlWidth + DeleteControlWidth;
    private const long RepeatedDeleteGuardMilliseconds = 500;

    private readonly Func<string, string> text;
    private readonly TaskManager taskManager = new();
    private readonly TaskCategoryCatalog categoryCatalog = new();
    private readonly TaskPersistenceCoordinator persistence;
    private readonly WorldTaskService worldTasks;
    private readonly ServerCapabilityNetwork serverCapabilities;
    private readonly ServerTaskSnapshotNetwork serverTaskSnapshots;
    private readonly ServerTaskActionNetwork serverTaskActions;
    private readonly Action<Action> postToServer;
    private readonly UiWindow window;
    private readonly KeyBinding openBinding;

    private volatile IReadOnlyList<EmberTask> displayedTasks = [];
    private TaskStorageLoadResult loadResult;
    private EmberTaskId? selectedTaskId;
    private bool selectedTaskIsWorld;
    private Guid? selectedServerTaskId;
    private bool selectedServerTaskIsShared;
    private bool inlineTaskCreationActive;
    private bool inlineTaskIsWorld;
    private ServerTaskScope? inlineServerTaskScope;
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
    private volatile string? actionError;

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
        string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.worldTasks = worldTasks ?? throw new ArgumentNullException(nameof(worldTasks));
        this.serverCapabilities = serverCapabilities ?? throw new ArgumentNullException(nameof(serverCapabilities));
        this.serverTaskSnapshots = serverTaskSnapshots ?? throw new ArgumentNullException(nameof(serverTaskSnapshots));
        this.serverTaskActions = serverTaskActions ?? throw new ArgumentNullException(nameof(serverTaskActions));
        this.postToServer = postToServer ?? throw new ArgumentNullException(nameof(postToServer));

        persistence = new TaskPersistenceCoordinator(taskManager, categoryCatalog, new LocalTaskStorage(dataDirectory));
        loadResult = persistence.Load();

        // The Player style intentionally uses Kiln's modern in-game look rather than the legacy classic window scale.
#pragma warning disable KILN150
        window = KilnUi.Window(
            Text("window.title"),
            Draw,
            new UiWindowOptions
            {
                StartOpen = false,
                Width = 560,
                Height = 620,
                Position = (0.5f, 0.5f),
                FirstUsePivot = (0.5f, 0.5f),
                Interactive = true,
                AutoResize = false,
                PlacementId = "local-tasks",
                RememberPlacement = true,
                AcceptDock = true,
                Style = UiStyle.Player
            });
        window.TitleNote = $"v{version}";

#pragma warning restore KILN150

        openBinding = KeyBindings.Register(
            "ember-tasks.open-local-tasks",
            "F8",
            ToggleWindowLayout,
            Text("key.openTasks"),
            Text("key.category"));

        if (loadResult.CanRestore)
        {
            RefreshDisplayedTasks(CreateQuery());
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        openBinding.Dispose();
        window.Dispose();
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
            if (inlineTaskCreationActive && inlineServerTaskScope is null)
            {
                CancelInlineTaskCreation();
            }

            DrawServerTasks(ui);
            return;
        }

        if (inlineServerTaskScope is not null)
        {
            CancelInlineTaskCreation();
        }

        DrawActionError(ui, actionError);
        DrawBorderlessTaskList(ui, "task-list", DrawTaskLists);
    }

    private void DrawTaskLists(UiDraw ui)
    {
        DrawTaskListSection(ui, Text("list.personalTasks"), displayedTasks, isWorld: false);

        if (!worldTasks.View.IsAvailable)
        {
            return;
        }

        ui.Spacing();
        DrawTaskListSection(ui, Text("list.worldTasks"), worldTasks.View.Tasks, isWorld: true);
    }

    private void DrawServerTasks(UiDraw ui)
    {
        selectedTaskId = null;
        DrawServerTaskStatus(ui);
        ui.Separator();

        // A local error means that nothing was sent. Otherwise the server's own refusal is the relevant message.
        DrawActionError(ui, actionError ?? serverTaskActions.LastError);
        DrawBorderlessTaskList(ui, "server-task-list", DrawServerTaskLists);
    }

    /// <summary>
    /// Draws a scrollable task list without the nested child-panel frame or inset padding.
    /// </summary>
    /// <remarks>
    /// The child region remains necessary for scrolling long task lists. Its visual frame is deliberately removed so
    /// task rows use the primary window's available width and align with its content edge.
    /// </remarks>
    private static void DrawBorderlessTaskList(UiDraw ui, string id, Action<UiDraw> drawContents)
    {
        using (ui.PushColor(UiColorSlot.ChildBg, new Color(0, 0, 0, 0)))
        using (ui.PushColor(UiColorSlot.Border, new Color(0, 0, 0, 0)))
        using (ui.PushVar(UiStyleVar.WindowPadding, 0, 0))
        using (ui.PushVar(UiStyleVar.ChildBorderSize, 0, 0))
        {
            if (ui.BeginChild(id, 0, 540 * ui.Scale))
            {
                drawContents(ui);
            }

            ui.EndChild();
        }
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

        if (snapshot.Personal.IsAvailable)
        {
            DrawServerTaskListSection(ui, Text("list.serverPersonalTasks"), snapshot.Personal.Tasks, isShared: false);
            showedSection = true;
        }

        if (snapshot.Shared.IsAvailable)
        {
            if (showedSection)
            {
                ui.Spacing();
            }

            DrawServerTaskListSection(ui, Text("list.sharedServerTasks"), snapshot.Shared.Tasks, isShared: true);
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

        if (IsCreatingInlineServerTask(isShared))
        {
            ui.SetNextItemOpen(true);
        }

        var isOpen = ui.TreeNode($"{heading}##server-{(isShared ? "shared" : "personal")}-tasks");
        ui.SameLine();

        if (CanManageServerScope(isShared) && serverTaskActions.IsAvailable)
        {
            if (ui.SmallButton($"+##new-server-{(isShared ? "shared" : "personal")}-task"))
            {
                BeginInlineServerTaskCreation(isShared);
            }

            ui.Tooltip(Text("button.new"));
        }

        if (!isOpen)
        {
            return;
        }

        ui.Separator();

        DrawInlineServerTaskCreation(ui, isShared);

        if (tasks.Count == 0)
        {
            ui.TextDisabled(Text("list.empty"));
            ui.TreePop();
            return;
        }

        foreach (var task in tasks)
        {
            var rowStartX = ui.Cursor.X;
            var isSelected = selectedServerTaskId == task.Id && selectedServerTaskIsShared == isShared;
            var isCompleted = task.Status == EmberTaskStatus.Completed;

            if (CanCompleteServerScope(isShared) && serverTaskActions.IsAvailable)
            {
                if (CompactCheckbox(ui, $"##server-completed-{task.Id}", ref isCompleted))
                {
                    QueueServerStatusChange(task, isShared, isCompleted);
                }

                ui.SameLine();
            }

            var titleStart = ui.Cursor;

            if (IsEditingServerTask(task.Id, isShared))
            {
                DrawInlineServerTaskTitleEdit(ui, task, isShared);
                continue;
            }

            var interaction = DrawTaskSelectable(
                ui,
                task.Title,
                $"##server-{task.Id}",
                rowStartX,
                isSelected,
                isCompleted,
                task.Priority,
                RowControlsWidth * ui.Scale);

            var rowEndY = ui.Cursor.Y;

            if (CanManageServerScope(isShared) && serverTaskActions.IsAvailable)
            {
                ui.SetCursor(titleStart.X + MathF.Max(0, titleStart.AvailWidth - (RowControlsWidth * ui.Scale)), titleStart.Y);
                DrawPriorityCycleControl(ui, $"server-{task.Id}", task.Priority, () => QueueServerPriorityChange(task, isShared));
                ui.SetCursor(titleStart.X + MathF.Max(0, titleStart.AvailWidth - (DeleteControlWidth * ui.Scale)), titleStart.Y);
                DrawDeleteControl(ui, $"server-{task.Id}", () => QueueServerDelete(task, isShared));
                ui.SetCursor(rowStartX, rowEndY);
            }

            if (interaction.MouseClicked && IsTaskTitleDoubleClick($"server:{isShared}:{task.Id}"))
            {
                BeginServerTaskTitleEdit(task, isShared);
            }
            else if (interaction.Activated)
            {
                SelectServerTask(task, isShared);
            }
        }

        ui.TreePop();
    }

    private void DrawTaskListSection(UiDraw ui, string heading, IReadOnlyList<EmberTask> tasks, bool isWorld)
    {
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

        if (IsCreatingInlineLocalTask(isWorld))
        {
            ui.SetNextItemOpen(true);
        }

        var isOpen = ui.TreeNode($"{heading}##{(isWorld ? "world" : "personal")}-tasks");
        ui.SameLine();

        if (ui.SmallButton($"+##new-{(isWorld ? "world" : "personal")}-task"))
        {
            BeginInlineLocalTaskCreation(isWorld);
        }

        ui.Tooltip(Text("button.new"));

        if (isOpen)
        {
            ui.Separator();

            DrawInlineLocalTaskCreation(ui, isWorld);

            if (tasks.Count == 0)
            {
                ui.TextDisabled(Text("list.empty"));
            }
            else
            {
                foreach (var task in tasks)
                {
                    var rowStartX = ui.Cursor.X;
                    var isSelected = selectedTaskId == task.Id && selectedTaskIsWorld == isWorld;
                    var isCompleted = task.Status == EmberTaskStatus.Completed;

                    if (CompactCheckbox(ui, $"##completed-{task.Id}", ref isCompleted))
                    {
                        QueueCompletionChange(task.Id, isWorld, isCompleted);
                    }

                    ui.SameLine();

                    var titleStart = ui.Cursor;

                    if (IsEditingLocalTask(task.Id, isWorld))
                    {
                        DrawInlineLocalTaskTitleEdit(ui, task, isWorld);
                        continue;
                    }

                    var interaction = DrawTaskSelectable(
                        ui,
                        task.Title,
                        $"##{task.Id}",
                        rowStartX,
                        isSelected,
                        isCompleted,
                        task.Priority,
                        RowControlsWidth * ui.Scale);

                    var rowEndY = ui.Cursor.Y;
                    ui.SetCursor(titleStart.X + MathF.Max(0, titleStart.AvailWidth - (RowControlsWidth * ui.Scale)), titleStart.Y);
                    DrawPriorityCycleControl(ui, $"local-{task.Id}", task.Priority, () => QueueLocalPriorityChange(task, isWorld));
                    ui.SetCursor(titleStart.X + MathF.Max(0, titleStart.AvailWidth - (DeleteControlWidth * ui.Scale)), titleStart.Y);
                    DrawDeleteControl(ui, $"local-{task.Id}", () => QueueLocalDelete(task.Id, isWorld));
                    ui.SetCursor(rowStartX, rowEndY);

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

            ui.TreePop();
        }
    }

    private void DrawInlineLocalTaskCreation(UiDraw ui, bool isWorld)
    {
        if (!IsCreatingInlineLocalTask(isWorld))
        {
            return;
        }

        DrawInlineTaskTitleField(
            ui,
            $"##inline-{(isWorld ? "world" : "personal")}-task",
            ref inlineTaskTitle,
            ref focusInlineTaskTitle,
            () =>
        {
            var draft = new TaskDraft(inlineTaskTitle, null, TaskCategories.Other, TaskPriority.Low);
            var query = CreateQuery();
            QueueTaskAction(isWorld, manager => manager.Create(draft, DateTimeOffset.UtcNow), query);
            CancelInlineTaskCreation();
        },
            CancelInlineTaskCreation,
            commitOnFocusLoss: false,
            Text("editor.inlineTitleHint"));
    }

    private void DrawInlineServerTaskCreation(UiDraw ui, bool isShared)
    {
        if (!IsCreatingInlineServerTask(isShared))
        {
            return;
        }

        DrawInlineTaskTitleField(
            ui,
            $"##inline-server-{(isShared ? "shared" : "personal")}-task",
            ref inlineTaskTitle,
            ref focusInlineTaskTitle,
            () =>
        {
            QueueServerAction(
                ServerTaskAction.Create,
                isShared,
                Guid.Empty,
                inlineTaskTitle,
                null,
                TaskCategories.Other.Value,
                TaskPriority.Low);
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

        var submitted = ui.TextField(
                id,
                ref value,
                TaskModelValidation.MaximumTitleLength * 4,
                UiTextFieldFlags.EnterReturns,
                0,
                0);
        var field = ui.LastItem;
        ui.Tooltip(tooltip);

        // The field allows longer input than a title may have. Such input stays open for correction instead of being
        // sent, refused, and lost.
        var isTooLong = TaskModelValidation.IsTitleTooLong(value, unchangedTitle);

        if (isTooLong)
        {
            using (ui.PushColor(UiColorSlot.Text, ErrorTextColor))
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

    private void DrawInlineLocalTaskTitleEdit(UiDraw ui, EmberTask task, bool isWorld)
    {
        DrawInlineTaskTitleField(
            ui,
            $"##edit-{(isWorld ? "world" : "personal")}-{task.Id}",
            ref editingTaskTitle,
            ref focusEditingTaskTitle,
            () =>
            {
                var draft = new TaskDraft(editingTaskTitle, task.Description, task.Category, task.Priority);
                QueueTaskAction(isWorld, manager => manager.Edit(task.Id, draft, DateTimeOffset.UtcNow), CreateQuery());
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
                    task.Priority);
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

    private void QueueLocalPriorityChange(EmberTask task, bool isWorld)
    {
        var draft = new TaskDraft(task.Title, task.Description, task.Category, NextPriority(task.Priority));
        QueueTaskAction(isWorld, manager => manager.Edit(task.Id, draft, DateTimeOffset.UtcNow), CreateQuery());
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
            NextPriority(task.Priority));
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
        TaskPriority taskPriority)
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
            taskPriority);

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
            var failureMessage = Text("error.operationFailed");
            postToServer(() => actionError = worldTasks.TryApply(operation, query) ? null : failureMessage);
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
        catch (Exception)
        {
            taskManager.ReplaceAll(previousTasks);
            actionError = Text("error.operationFailed");
        }
    }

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
        if (!CanManageServerScope(isShared) || !serverTaskActions.IsAvailable)
        {
            return;
        }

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

    private void BeginInlineLocalTaskCreation(bool isWorld)
    {
        inlineTaskCreationActive = true;
        inlineTaskIsWorld = isWorld;
        inlineServerTaskScope = null;
        inlineTaskTitle = string.Empty;
        focusInlineTaskTitle = true;
        actionError = null;
    }

    private void BeginInlineServerTaskCreation(bool isShared)
    {
        inlineTaskCreationActive = true;
        inlineTaskIsWorld = false;
        inlineServerTaskScope = isShared ? ServerTaskScope.Shared : ServerTaskScope.Personal;
        inlineTaskTitle = string.Empty;
        focusInlineTaskTitle = true;
        actionError = null;
    }

    private void CancelInlineTaskCreation()
    {
        inlineTaskCreationActive = false;
        inlineTaskIsWorld = false;
        inlineServerTaskScope = null;
        inlineTaskTitle = string.Empty;
        focusInlineTaskTitle = false;
    }

    private bool IsCreatingInlineLocalTask(bool isWorld) =>
        inlineTaskCreationActive && inlineServerTaskScope is null && inlineTaskIsWorld == isWorld;

    private bool IsCreatingInlineServerTask(bool isShared) =>
        inlineTaskCreationActive
        && inlineServerTaskScope == (isShared ? ServerTaskScope.Shared : ServerTaskScope.Personal);

    private void ToggleWindowLayout()
    {
        if (window.Open)
        {
            CloseWindowLayout();
            return;
        }

        window.Resize(560, 620);
        window.Show();
    }

    private void CloseWindowLayout()
    {
        CancelInlineTaskCreation();
        CancelTaskTitleEdit();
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

    private static Color ErrorTextColor => new(218, 83, 78);

    private static Color DeleteTextColor => new(170, 170, 170);

    private static Color PriorityTextColor(TaskPriority priority) => priority switch
    {
        TaskPriority.Low => new Color(94, 181, 97),
        TaskPriority.High => new Color(218, 83, 78),
        _ => new Color(225, 188, 67)
    };

    private TaskRowInteraction DrawTaskSelectable(
        UiDraw ui,
        string title,
        string id,
        float rowStartX,
        bool isSelected,
        bool isCompleted,
        TaskPriority priority,
        float reservedEndWidth)
    {
        var cursor = ui.Cursor;
        var horizontalPadding = 4 * ui.Scale;
        var verticalPadding = 2 * ui.Scale;
        var displayedTitleLines = WrapTaskTitle(title);
        var displayedTitle = string.Join("\n", displayedTitleLines);
        var rowWidth = MathF.Max(1, cursor.AvailWidth - reservedEndWidth);
        var wrappedWidth = MathF.Max(1, rowWidth - horizontalPadding);
        var wrappedTitleSize = ui.MeasureText(displayedTitle, 0, wrappedWidth);
        var rowHeight = MathF.Max(cursor.LineHeight, wrappedTitleSize.Height + (verticalPadding * 2));
        var priorityColor = PriorityTextColor(priority);
        bool wasSelected;

        using (ui.PushColor(UiColorSlot.Text, priorityColor))
        {
            wasSelected = ui.Selectable(
                id,
                isSelected,
                rowWidth,
                rowHeight,
                UiSelectableFlags.AllowOverlap | UiSelectableFlags.AllowDoubleClick);
        }

        var selectableItem = ui.LastItem;
        ui.SetCursor(cursor.X + horizontalPadding, cursor.Y + verticalPadding);

        using (ui.PushColor(UiColorSlot.Text, priorityColor))
        {
            ui.TextWrapped(displayedTitle);
        }

        var titleItem = ui.LastItem;
        ui.SetCursor(rowStartX, cursor.Y + rowHeight);

        if (!isCompleted || !titleItem.Visible)
        {
            return new TaskRowInteraction(wasSelected, selectableItem.Clicked);
        }

        var lineThickness = MathF.Max(1, ui.Scale);
        var lineHeight = MathF.Max(1, titleItem.MaxY - titleItem.MinY) / displayedTitleLines.Count;

        for (var lineIndex = 0; lineIndex < displayedTitleLines.Count; lineIndex++)
        {
            var lineWidth = ui.MeasureText(displayedTitleLines[lineIndex]).Width;
            var lineY = titleItem.MinY + (lineHeight * (lineIndex + 0.5f));
            ui.DrawRect(
                titleItem.MinX,
                lineY,
                MathF.Min(titleItem.MinX + lineWidth, selectableItem.MaxX),
                lineY + lineThickness,
                priorityColor,
                0,
                filled: true);
        }

        return new TaskRowInteraction(wasSelected, selectableItem.Clicked);
    }

    private void DrawPriorityCycleControl(UiDraw ui, string taskKey, TaskPriority priority, Action cyclePriority)
    {
        using (ui.PushColor(UiColorSlot.Text, PriorityTextColor(priority)))
        {
            if (ui.SmallButton($"✦##priority-{taskKey}"))
            {
                cyclePriority();
            }
        }

        ui.Tooltip($"{Text("editor.priorityCycleHint")} {PriorityText(priority)}.");
    }

    private void DrawDeleteControl(UiDraw ui, string taskKey, Action deleteTask)
    {
        bool clicked;

        using (ui.PushColor(UiColorSlot.Text, DeleteTextColor))
        {
            clicked = ui.SmallButton($"x##delete-{taskKey}");
        }

        ui.Tooltip(Text("button.delete"));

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

        using (ui.PushColor(UiColorSlot.Text, ErrorTextColor))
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

    private readonly record struct TaskRowInteraction(bool Activated, bool MouseClicked);

    private static IReadOnlyList<string> WrapTaskTitle(string title)
    {
        var lines = new List<string>();
        var words = title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var currentLine = string.Empty;

        foreach (var originalWord in words)
        {
            var word = originalWord;

            while (word.Length > TaskTitleLineCharacterLimit)
            {
                if (currentLine.Length > 0)
                {
                    lines.Add(currentLine);
                    currentLine = string.Empty;
                }

                lines.Add(word[..TaskTitleLineCharacterLimit]);
                word = word[TaskTitleLineCharacterLimit..];
            }

            if (currentLine.Length == 0)
            {
                currentLine = word;
            }
            else if (currentLine.Length + 1 + word.Length <= TaskTitleLineCharacterLimit)
            {
                currentLine = $"{currentLine} {word}";
            }
            else
            {
                lines.Add(currentLine);
                currentLine = word;
            }
        }

        if (currentLine.Length > 0)
        {
            lines.Add(currentLine);
        }

        return lines.Count == 0 ? [string.Empty] : lines;
    }

    private static bool CompactCheckbox(UiDraw ui, string label, ref bool value)
    {
        using (ui.PushVar(UiStyleVar.FramePadding, 1, 1))
        using (ui.PushVar(UiStyleVar.FrameRounding, 8))
        {
            return ui.Checkbox(label, ref value);
        }
    }

    private string Text(string key) => text(key);
}
