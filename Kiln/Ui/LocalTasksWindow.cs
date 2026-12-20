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
    private static readonly TaskPriority[] Priorities = Enum.GetValues<TaskPriority>();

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
    private readonly UiWindow taskDetailsWindow;
    private readonly UiWindow taskEditorWindow;
    private readonly KeyBinding openBinding;

    private volatile IReadOnlyList<EmberTask> displayedTasks = [];
    private TaskStorageLoadResult loadResult;
    private EmberTaskId? selectedTaskId;
    private bool selectedTaskIsWorld;
    private Guid? selectedServerTaskId;
    private bool selectedServerTaskIsShared;
    private EmberTaskId? editorTaskId;
    private bool editorTaskIsWorld;
    private Guid? editorServerTaskId;
    private ServerTaskScope? editorServerScope;
    private string title = string.Empty;
    private string description = string.Empty;
    private bool inlineTaskCreationActive;
    private bool inlineTaskIsWorld;
    private ServerTaskScope? inlineServerTaskScope;
    private bool focusInlineTaskTitle;
    private string inlineTaskTitle = string.Empty;
    private string categoryName = string.Empty;
    private int categoryIndex;
    private int priorityIndex;
    private int scopeIndex;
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

        taskDetailsWindow = KilnUi.Window(
            Text("detail.heading"),
            DrawTaskDetailsWindow,
            new UiWindowOptions
            {
                StartOpen = false,
                Width = 470,
                Height = 270,
                Position = (0.5f, 0.5f),
                FirstUsePivot = (0.5f, 0.5f),
                Interactive = true,
                PlacementId = "task-details",
                RememberPlacement = true,
                Style = UiStyle.Player
            });

        taskEditorWindow = KilnUi.Window(
            Text("editor.newTask"),
            DrawTaskEditorWindow,
            new UiWindowOptions
            {
                StartOpen = false,
                Width = 470,
                Height = 350,
                Position = (0.5f, 0.5f),
                FirstUsePivot = (0.5f, 0.5f),
                Interactive = true,
                PlacementId = "task-editor",
                RememberPlacement = true,
                AcceptDock = true,
                Style = UiStyle.Player
            });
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
        taskEditorWindow.Dispose();
        taskDetailsWindow.Dispose();
        window.Dispose();
        persistence.Dispose();
    }

    private void Draw(UiDraw ui)
    {
        if (ui.KeyPressed(UiKey.Escape, claim: true))
        {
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

        if (editorServerScope is not null)
        {
            editorServerScope = null;
            editorServerTaskId = null;
            CloseTaskEditor();
        }

        EnsureAvailableScope();
        EnsureCategorySelection();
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
        if (editorServerScope is null && taskEditorWindow.Open)
        {
            CloseTaskEditor();
        }

        selectedTaskId = null;
        DrawServerTaskStatus(ui);
        ui.Separator();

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

            if (DrawTaskSelectable(ui, task.Title, $"##server-{task.Id}", rowStartX, isSelected, isCompleted, task.Priority))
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

                    if (DrawTaskSelectable(ui, task.Title, $"##{task.Id}", rowStartX, isSelected, isCompleted, task.Priority))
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

        DrawInlineTaskTitleField(ui, $"##inline-{(isWorld ? "world" : "personal")}-task", () =>
        {
            var draft = new TaskDraft(inlineTaskTitle, null, TaskCategories.Other, TaskPriority.Low);
            var query = CreateQuery();
            QueueTaskAction(isWorld, manager => manager.Create(draft, DateTimeOffset.UtcNow), query);
            CancelInlineTaskCreation();
        });
    }

    private void DrawInlineServerTaskCreation(UiDraw ui, bool isShared)
    {
        if (!IsCreatingInlineServerTask(isShared))
        {
            return;
        }

        DrawInlineTaskTitleField(ui, $"##inline-server-{(isShared ? "shared" : "personal")}-task", () =>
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
        });
    }

    private void DrawInlineTaskTitleField(UiDraw ui, string id, Action createTask)
    {
        if (focusInlineTaskTitle)
        {
            ui.FocusKeyboardHere(0);
            focusInlineTaskTitle = false;
        }

        var submitted = ui.TextField(
                id,
                ref inlineTaskTitle,
                TaskModelValidation.MaximumTitleLength * 4,
                UiTextFieldFlags.EnterReturns,
                0,
                0);
        var field = ui.LastItem;

        if (submitted)
        {
            if (string.IsNullOrWhiteSpace(inlineTaskTitle))
            {
                CancelInlineTaskCreation();
            }
            else
            {
                createTask();
            }
        }
        else if (field.Deactivated && string.IsNullOrWhiteSpace(inlineTaskTitle))
        {
            CancelInlineTaskCreation();
        }

        ui.Tooltip(Text("editor.inlineTitleHint"));
    }

#pragma warning disable KILNX033 // Game-look action buttons are experimental; plain compact buttons remain the fallback.
    private void DrawTaskDetails(UiDraw ui)
    {
        var selectedTask = SelectedTask;

        if (selectedTask is null)
        {
            ui.TextDisabled(Text("detail.noSelection"));
            return;
        }

        ui.Text(selectedTask.Title);
        ui.TextDisabled($"{StatusText(selectedTask.Status)} · {PriorityText(selectedTask.Priority)} · {CategoryText(selectedTask.Category, selectedTaskIsWorld)}");
        ui.Spacing();

        if (DrawDetailActionButton(ui, Text("button.edit"), UiButtonKind.Primary))
        {
            OpenEditorForTask(selectedTask, selectedTaskIsWorld);
        }

        ui.SameLine();

        if (DrawDetailActionButton(ui, Text("button.delete"), UiButtonKind.Destructive))
        {
            QueueDelete(selectedTask.Id, selectedTaskIsWorld);
        }

        if (!string.IsNullOrEmpty(actionError))
        {
            ui.Spacing();
            ui.TextWrapped(actionError);
        }
        else if (selectedTaskIsWorld && worldTasks.View.LastActionFailed)
        {
            ui.Spacing();
            ui.TextWrapped(Text("error.operationFailed"));
        }
    }

    private void DrawTaskDetailsWindow(UiDraw ui)
    {
        if (!window.Open)
        {
            CloseWindowLayout();
            return;
        }

        if (ui.KeyPressed(UiKey.Escape, claim: true))
        {
            CloseWindowLayout();
            return;
        }

        if (UsesServerTasks)
        {
            DrawServerTaskDetails(ui);
            return;
        }

        DrawTaskDetails(ui);
    }

    private void DrawServerTaskDetails(UiDraw ui)
    {
        var selectedTask = SelectedServerTask;

        if (selectedTask is null)
        {
            ui.TextDisabled(Text("detail.noSelection"));
            return;
        }

        ui.Text(selectedTask.Title);
        ui.TextDisabled($"{StatusText(selectedTask.Status)} · {PriorityText(selectedTask.Priority)} · {ServerCategoryText(selectedTask.CategoryId)}");
        ui.Spacing();

        if (CanManageServerScope(selectedServerTaskIsShared) && serverTaskActions.IsAvailable)
        {
            if (DrawDetailActionButton(ui, Text("button.edit"), UiButtonKind.Primary))
            {
                OpenServerEditor(selectedTask, selectedServerTaskIsShared);
            }

            ui.SameLine();

            if (DrawDetailActionButton(ui, Text("button.delete"), UiButtonKind.Destructive))
            {
                QueueServerAction(
                    ServerTaskAction.Delete,
                    selectedServerTaskIsShared,
                    selectedTask.Id,
                    null,
                    null,
                    null,
                    TaskPriority.Normal);
            }
        }
        else
        {
            ui.TextDisabled(serverTaskActions.IsAvailable ? Text("server.readOnly") : Text("server.actionsUnavailable"));
        }

        if (!string.IsNullOrEmpty(actionError))
        {
            ui.Spacing();
            ui.TextWrapped(actionError);
        }
        else if (!string.IsNullOrEmpty(serverTaskActions.LastError))
        {
            ui.Spacing();
            ui.TextWrapped(serverTaskActions.LastError);
        }
    }

    private void DrawTaskEditorWindow(UiDraw ui)
    {
        if (UsesServerTasks)
        {
            DrawServerTaskEditor(ui);
            return;
        }

        if (ui.KeyPressed(UiKey.Escape, claim: true))
        {
            CloseTaskEditor();
            return;
        }

        var editedTask = EditorTask;

        if (editedTask is null)
        {
            CloseTaskEditor();
            return;
        }

        DrawEditorScopeNote(ui, editorTaskIsWorld ? Text("editor.worldTaskHint") : Text("editor.personalTaskHint"));
        DrawEditorFields(ui, "##title", "##category", "##priority", EditorCategoryLabels());
        DrawCategoryManagement(ui);

        if (DrawEditorSubmitButtons(ui, Text("button.save")))
        {
            QueueEdit(editedTask.Id, editorTaskIsWorld);
        }

        DrawEditorError(ui, actionError);
    }

    private void DrawServerTaskEditor(UiDraw ui)
    {
        if (editorServerScope is not ServerTaskScope scope || !CanManageServerScope(scope == ServerTaskScope.Shared) || !serverTaskActions.IsAvailable)
        {
            CloseTaskEditor();
            return;
        }

        if (ui.KeyPressed(UiKey.Escape, claim: true))
        {
            CloseTaskEditor();
            return;
        }

        var editedTask = EditorServerTask;

        if (editedTask is null)
        {
            CloseTaskEditor();
            return;
        }

        DrawEditorScopeNote(ui, scope == ServerTaskScope.Shared
            ? Text("editor.sharedServerTaskHint")
            : Text("editor.personalServerTaskHint"));
        DrawEditorFields(ui, "##server-title", "##server-category", "##server-priority", ServerCategoryLabels());

        if (DrawEditorSubmitButtons(ui, Text("button.save")))
        {
            QueueServerAction(
                ServerTaskAction.Edit,
                scope == ServerTaskScope.Shared,
                editedTask.Id,
                title,
                description,
                ServerEditorCategories[categoryIndex].Id.Value,
                Priorities[priorityIndex]);
        }

        DrawEditorError(ui, actionError ?? serverTaskActions.LastError);
    }

#pragma warning disable KILNX033 // Game-look widgets are experimental; every field retains a plain widget fallback.
    private void DrawEditorScopeNote(UiDraw ui, string scopeNote)
    {
        ui.TextDisabled(scopeNote);
        ui.Separator();
        ui.Spacing();
    }

    private void DrawEditorFields(
        UiDraw ui,
        string titleId,
        string categoryId,
        string priorityId,
        IReadOnlyList<string> categoryLabels)
    {
        if (UiWidgets.Available)
        {
            ui.TextBox(
                titleId,
                ref title,
                Text("editor.titlePlaceholder"),
                TaskModelValidation.MaximumTitleLength * 4,
                new UiWidgetOptions { Width = -1 });
        }
        else
        {
            ui.Text(Text("editor.title"));
            ui.InputText(titleId, ref title, TaskModelValidation.MaximumTitleLength * 4);
        }

        if (ui.BeginTableWith(
                "editor-options",
                new UiTableOptions { HeaderRow = false },
                [
                    new UiTableColumn("editor-category", 1, UiColumnSizing.Stretch, TextAlign.Left, true),
                    new UiTableColumn("editor-priority", 1, UiColumnSizing.Stretch, TextAlign.Left, true)
                ]))
        {
            ui.NextRow();

            if (ui.NextColumn())
            {
                ui.TextDisabled(Text("editor.category"));
                DrawEditorDropdown(ui, categoryId, ref categoryIndex, categoryLabels);
            }

            if (ui.NextColumn())
            {
                ui.TextDisabled(Text("editor.priority"));
                DrawEditorDropdown(ui, priorityId, ref priorityIndex, PriorityLabels());
            }

            ui.EndTable();
        }

        ui.Spacing();
    }

    private static void DrawEditorDropdown(UiDraw ui, string id, ref int selectedIndex, IReadOnlyList<string> labels)
    {
        if (UiWidgets.Available)
        {
            ui.Dropdown(id, ref selectedIndex, labels, new UiWidgetOptions { Width = -1 });
            return;
        }

        ui.Combo(id, ref selectedIndex, labels);
    }

    private bool DrawEditorSubmitButtons(UiDraw ui, string submitLabel)
    {
        if (UiWidgets.Available)
        {
            var submitted = ui.ActionButton(submitLabel, UiButtonKind.Primary, new UiWidgetOptions { Compact = true });
            ui.SameLine();

            if (ui.ActionButton(Text("button.cancel"), UiButtonKind.Secondary, new UiWidgetOptions { Compact = true }))
            {
                CloseTaskEditor();
            }

            return submitted;
        }

        var submittedFallback = ui.Button(submitLabel);
        ui.SameLine();

        if (ui.Button(Text("button.cancel")))
        {
            CloseTaskEditor();
        }

        return submittedFallback;
    }

    private static bool DrawDetailActionButton(UiDraw ui, string label, UiButtonKind kind)
    {
        if (UiWidgets.Available)
        {
            return ui.ActionButton(label, kind, new UiWidgetOptions { Compact = true });
        }

        return ui.SmallButton(label);
    }

    private static void DrawEditorError(UiDraw ui, string? error)
    {
        if (string.IsNullOrEmpty(error))
        {
            return;
        }

        ui.Spacing();
        ui.TextWrapped(error);
    }
#pragma warning restore KILNX033

    private void DrawCategoryManagement(UiDraw ui)
    {
        var categories = EditorCategories;
        var selectedCategory = categories[categoryIndex];

        ui.Text(Text("categoryManagement.label"));
        ui.InputText("##category-name", ref categoryName, 48);

        if (ui.Button(Text("button.addCategory")))
        {
            QueueCategoryAction(editorTaskIsWorld, (_, catalog) => catalog.Create(categoryName));
        }

        if (selectedCategory.IsBuiltIn)
        {
            return;
        }

        ui.SameLine();
        if (ui.Button(Text("button.renameCategory")))
        {
            QueueCategoryAction(editorTaskIsWorld, (_, catalog) => catalog.Rename(selectedCategory.Id, categoryName));
        }

        ui.SameLine();
        if (ui.Button(Text("button.deleteCategory")))
        {
            QueueCategoryAction(editorTaskIsWorld, (manager, catalog) => catalog.Delete(selectedCategory.Id, manager.Snapshot()));
        }
    }

    private void QueueEdit(EmberTaskId id, bool isWorld)
    {
        var draft = CreateDraft();
        var query = CreateQuery();

        QueueTaskAction(isWorld, manager => manager.Edit(id, draft, DateTimeOffset.UtcNow), query);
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

        if (action is ServerTaskAction.Create or ServerTaskAction.Edit)
        {
            CloseTaskEditor();
        }
    }

    private void QueueDelete(EmberTaskId id, bool isWorld)
    {
        var query = CreateQuery();

        QueueTaskAction(isWorld, manager => manager.Delete(id), query);
    }

    private void QueueRefresh(TaskQuery query)
    {
        Client.Post(() => RefreshDisplayedTasks(query));

        if (worldTasks.View.IsAvailable)
        {
            postToServer(() => worldTasks.Refresh(query));
        }
    }

    private void QueueTaskAction(bool isWorld, Action<TaskManager> operation, TaskQuery query)
    {
        if (isWorld)
        {
            postToServer(() => worldTasks.TryApply(operation, query));
            return;
        }

        Client.Post(() => RunLocalTaskAction(() => operation(taskManager), query));
    }

    private void QueueCategoryAction(bool isWorld, Action<TaskManager, TaskCategoryCatalog> operation)
    {
        var query = CreateQuery();

        if (isWorld)
        {
            postToServer(() => worldTasks.TryApply(operation, query));
            return;
        }

        Client.Post(() => RunLocalCategoryAction(operation, query));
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

    private void RunLocalCategoryAction(Action<TaskManager, TaskCategoryCatalog> action, TaskQuery query)
    {
        var previousTasks = taskManager.Snapshot();
        var previousCategories = categoryCatalog.CustomSnapshot();

        try
        {
            action(taskManager, categoryCatalog);
            actionError = null;
            categoryName = string.Empty;
            EnsureCategorySelection();
            RefreshDisplayedTasks(query);
        }
        catch (Exception)
        {
            taskManager.ReplaceAll(previousTasks);
            categoryCatalog.ReplaceCustom(previousCategories);
            actionError = Text("error.operationFailed");
        }
    }

    private void RefreshDisplayedTasks(TaskQuery query)
    {
        displayedTasks = taskManager.Query(query);
    }

    private void EnsureAvailableScope()
    {
        if (scopeIndex != 1 || worldTasks.View.IsAvailable)
        {
            return;
        }

        scopeIndex = 0;
        selectedTaskId = null;
        CloseTaskEditor();
        QueueRefresh(CreateQuery());
    }

    private void SelectTask(EmberTask task, bool isWorld)
    {
        selectedTaskId = task.Id;
        selectedTaskIsWorld = isWorld;
        selectedServerTaskId = null;
        scopeIndex = isWorld ? 1 : 0;
        actionError = null;
        ShowTaskDetails();
    }

    private void SelectServerTask(ServerTaskSnapshotTask task, bool isShared)
    {
        selectedServerTaskId = task.Id;
        selectedServerTaskIsShared = isShared;
        selectedTaskId = null;
        actionError = null;
        ShowTaskDetails();
    }

    private void OpenEditorForTask(EmberTask task, bool isWorld)
    {
        editorTaskId = task.Id;
        editorTaskIsWorld = isWorld;
        editorServerTaskId = null;
        editorServerScope = null;
        scopeIndex = isWorld ? 1 : 0;
        title = task.Title;
        description = task.Description ?? string.Empty;
        categoryIndex = EditorCategories.ToList().FindIndex(category => category.Id == task.Category);
        priorityIndex = Array.IndexOf(Priorities, task.Priority);
        actionError = null;
        taskEditorWindow.Title = Text(isWorld ? "editor.editWorldTask" : "editor.editPersonalTask");
        ReopenTaskEditor();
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

    private void OpenServerEditor(ServerTaskSnapshotTask task, bool isShared)
    {
        editorTaskId = null;
        editorServerTaskId = task.Id;
        editorServerScope = isShared ? ServerTaskScope.Shared : ServerTaskScope.Personal;
        title = task.Title;
        description = task.Description ?? string.Empty;
        categoryIndex = Array.FindIndex(
            ServerEditorCategories.ToArray(),
            category => string.Equals(category.Id.Value, task.CategoryId, StringComparison.Ordinal));
        categoryIndex = Math.Max(0, categoryIndex);
        priorityIndex = Array.IndexOf(Priorities, task.Priority);
        actionError = null;
        taskEditorWindow.Title = Text(isShared ? "editor.editSharedServerTask" : "editor.editPersonalServerTask");
        ReopenTaskEditor();
    }

    private void ReopenTaskEditor()
    {
        if (taskEditorWindow.Open)
        {
            taskEditorWindow.Hide();
        }

        taskEditorWindow.Resize(470, 350);
        taskEditorWindow.Show();

        var overviewWindow = KilnUi.FindWindow("ember-tasks", "local-tasks");
        if (overviewWindow is not null)
        {
            taskEditorWindow.DockTo(overviewWindow, DockSide.Right, 0);
        }

        if (taskDetailsWindow.Open)
        {
            DockTaskDetailsToEditor();
        }
    }

    private void ToggleWindowLayout()
    {
        if (window.Open)
        {
            CloseWindowLayout();
            return;
        }

        taskDetailsWindow.Resize(470, 270);
        window.Resize(560, 620);
        window.Show();
        ShowTaskDetails();
        DockTaskDetailsToOverview();
    }

    private void CloseWindowLayout()
    {
        CancelInlineTaskCreation();
        taskEditorWindow.Hide();
        taskDetailsWindow.Hide();
        window.Hide();
    }

    private void CloseTaskEditor()
    {
        taskEditorWindow.Hide();
    }

    private void ShowTaskDetails()
    {
        taskDetailsWindow.Show();
    }

    private void DockTaskDetailsToOverview()
    {
        var overviewWindow = KilnUi.FindWindow("ember-tasks", "local-tasks");
        if (overviewWindow is not null && taskDetailsWindow.DockedTo != overviewWindow)
        {
            taskDetailsWindow.DockTo(overviewWindow, DockSide.Right, 0);
        }
    }

    private void DockTaskDetailsToEditor()
    {
        var editorWindow = KilnUi.FindWindow("ember-tasks", "task-editor");
        if (editorWindow is not null && taskDetailsWindow.DockedTo != editorWindow)
        {
            taskDetailsWindow.DockTo(editorWindow, DockSide.Bottom, 0);
        }
    }

    private TaskDraft CreateDraft()
    {
        return new TaskDraft(title, description, EditorCategories[categoryIndex].Id, Priorities[priorityIndex]);
    }

    private TaskQuery CreateQuery()
    {
        return new TaskQuery();
    }

    private IReadOnlyList<TaskCategoryDefinition> ActiveCategories =>
        IsWorldScope ? worldTasks.View.Categories : categoryCatalog.Snapshot();

    private IReadOnlyList<TaskCategoryDefinition> EditorCategories =>
        editorTaskIsWorld && worldTasks.View.IsAvailable ? worldTasks.View.Categories : categoryCatalog.Snapshot();

    private EmberTask? SelectedTask => selectedTaskId.HasValue
        ? TasksFor(selectedTaskIsWorld).FirstOrDefault(task => task.Id == selectedTaskId.Value)
        : null;

    private ServerTaskSnapshotTask? SelectedServerTask
    {
        get
        {
            if (!selectedServerTaskId.HasValue)
            {
                return null;
            }

            var snapshot = serverTaskSnapshots.View;
            var tasks = selectedServerTaskIsShared ? snapshot.Shared.Tasks : snapshot.Personal.Tasks;
            return tasks.FirstOrDefault(task => task.Id == selectedServerTaskId.Value);
        }
    }

    private ServerTaskSnapshotTask? EditorServerTask
    {
        get
        {
            if (!editorServerTaskId.HasValue || editorServerScope is not ServerTaskScope scope)
            {
                return null;
            }

            var snapshot = serverTaskSnapshots.View;
            var tasks = scope == ServerTaskScope.Shared ? snapshot.Shared.Tasks : snapshot.Personal.Tasks;
            return tasks.FirstOrDefault(task => task.Id == editorServerTaskId.Value);
        }
    }

    private IReadOnlyList<TaskCategoryDefinition> ServerEditorCategories
    {
        get
        {
            var editedTask = EditorServerTask;

            if (editedTask is null)
            {
                return TaskCategories.BuiltInDefinitions;
            }

            var category = TaskCategoryId.From(editedTask.CategoryId);

            return TaskCategories.IsBuiltIn(category)
                ? TaskCategories.BuiltInDefinitions
                : [.. TaskCategories.BuiltInDefinitions, new TaskCategoryDefinition(category, Text("category.custom"), false)];
        }
    }

    private EmberTask? EditorTask => editorTaskId.HasValue
        ? TasksFor(editorTaskIsWorld).FirstOrDefault(task => task.Id == editorTaskId.Value)
        : null;

    private bool IsWorldScope => scopeIndex == 1 && worldTasks.View.IsAvailable;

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

    private string[] EditorCategoryLabels() => EditorCategories.Select(CategoryText).ToArray();

    private string[] PriorityLabels() => Priorities.Select(PriorityText).ToArray();

    private string[] ServerCategoryLabels() => ServerEditorCategories.Select(CategoryText).ToArray();

    private string CategoryText(TaskCategoryDefinition category) => category.IsBuiltIn
        ? Text($"category.{category.Id.Value}")
        : category.Name;

    private string CategoryText(TaskCategoryId categoryId, bool isWorld) => CategoryText(CategoriesFor(isWorld).FirstOrDefault(category => category.Id == categoryId)
        ?? new TaskCategoryDefinition(categoryId, categoryId.Value, false));

    private string ServerCategoryText(string categoryId) => categoryId switch
    {
        "building" => Text("category.building"),
        "crafting" => Text("category.crafting"),
        "gathering" => Text("category.gathering"),
        "farming" => Text("category.farming"),
        "exploration" => Text("category.exploration"),
        "combat" => Text("category.combat"),
        "trading" => Text("category.trading"),
        "logistics" => Text("category.logistics"),
        "other" => Text("category.other"),
        _ => Text("category.custom")
    };

    private string PriorityText(TaskPriority priority) => Text($"priority.{priority.ToString().ToLowerInvariant()}");

    private string StatusText(EmberTaskStatus status) => Text($"status.{status.ToString().ToLowerInvariant()}");

    private static Color PriorityTextColor(TaskPriority priority) => priority switch
    {
        TaskPriority.Low => new Color(94, 181, 97),
        TaskPriority.High => new Color(218, 83, 78),
        _ => new Color(225, 188, 67)
    };

    private static bool DrawTaskSelectable(
        UiDraw ui,
        string title,
        string id,
        float rowStartX,
        bool isSelected,
        bool isCompleted,
        TaskPriority priority)
    {
        var cursor = ui.Cursor;
        var horizontalPadding = 4 * ui.Scale;
        var verticalPadding = 2 * ui.Scale;
        var displayedTitleLines = WrapTaskTitle(title);
        var displayedTitle = string.Join("\n", displayedTitleLines);
        var wrappedWidth = MathF.Max(1, cursor.AvailWidth - horizontalPadding);
        var wrappedTitleSize = ui.MeasureText(displayedTitle, 0, wrappedWidth);
        var rowHeight = MathF.Max(cursor.LineHeight, wrappedTitleSize.Height + (verticalPadding * 2));
        var priorityColor = PriorityTextColor(priority);
        bool wasSelected;

        using (ui.PushColor(UiColorSlot.Text, priorityColor))
        {
            wasSelected = ui.Selectable(id, isSelected, 0, rowHeight, UiSelectableFlags.AllowOverlap);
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
            return wasSelected;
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

        return wasSelected;
    }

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

    private IReadOnlyList<EmberTask> TasksFor(bool isWorld) =>
        isWorld && worldTasks.View.IsAvailable ? worldTasks.View.Tasks : displayedTasks;

    private IReadOnlyList<TaskCategoryDefinition> CategoriesFor(bool isWorld) =>
        isWorld && worldTasks.View.IsAvailable ? worldTasks.View.Categories : categoryCatalog.Snapshot();

    private string Text(string key) => text(key);

    private void EnsureCategorySelection()
    {
        var categories = ActiveCategories;
        categoryIndex = Math.Clamp(categoryIndex, 0, categories.Count - 1);
    }
}
