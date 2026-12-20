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
    private static readonly TaskPriority[] Priorities = Enum.GetValues<TaskPriority>();
    private static readonly EmberTaskStatus[] Statuses = Enum.GetValues<EmberTaskStatus>();
    private static readonly TaskSortField[] SortFields = Enum.GetValues<TaskSortField>();
    private static readonly TaskSortDirection[] SortDirections = Enum.GetValues<TaskSortDirection>();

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
    private string categoryName = string.Empty;
    private int categoryIndex;
    private int priorityIndex;
    private string searchText = string.Empty;
    private int categoryFilterIndex;
    private int priorityFilterIndex;
    private int statusFilterIndex;
    private int sortFieldIndex;
    private int sortDirectionIndex = 1;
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
                Width = 900,
                Height = 620,
                Position = (0.5f, 0.5f),
                FirstUsePivot = (0.5f, 0.5f),
                Interactive = true,
                PlacementId = "local-tasks",
                RememberPlacement = true,
                Style = UiStyle.Player
            });
        window.TitleNote = $"v{version}";

        taskEditorWindow = KilnUi.Window(
            Text("editor.newTask"),
            DrawTaskEditorWindow,
            new UiWindowOptions
            {
                StartOpen = false,
                Width = 520,
                Height = 500,
                Position = (0.5f, 0.5f),
                FirstUsePivot = (0.5f, 0.5f),
                Interactive = true,
                PlacementId = "task-editor",
                RememberPlacement = true,
                Style = UiStyle.Player
            });
#pragma warning restore KILN150

        openBinding = KeyBindings.Register(
            "ember-tasks.open-local-tasks",
            "F8",
            window.Toggle,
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
        window.Dispose();
        persistence.Dispose();
    }

    private void Draw(UiDraw ui)
    {
        if (ui.KeyPressed(UiKey.Escape, claim: true))
        {
            taskEditorWindow.Hide();
            window.Hide();
            return;
        }

        if (!loadResult.CanRestore)
        {
            ui.TextWrapped(Text("storage.unavailable"));
            ui.Spacing();

            if (ui.Button(Text("button.close")))
            {
                window.Hide();
            }

            return;
        }

        if (UsesServerTasks)
        {
            DrawServerTasks(ui);
            return;
        }

        if (editorServerScope is not null)
        {
            editorServerScope = null;
            editorServerTaskId = null;
            taskEditorWindow.Hide();
        }

        EnsureAvailableScope();
        EnsureCategorySelection();
        DrawFilters(ui);
        ui.Separator();

        if (ui.BeginChild("task-list", 350 * ui.Scale, 0))
        {
            DrawTaskLists(ui);
        }

        ui.EndChild();
        ui.SameLine();

        if (ui.BeginChild("task-details", 0, 0))
        {
            DrawTaskDetails(ui);
        }

        ui.EndChild();
    }

    private void DrawFilters(UiDraw ui)
    {
        if (!ui.CollapsingHeader(Text("filter.heading")))
        {
            return;
        }

        var refreshNeeded = false;

        ui.Text(Text("filter.search"));
        if (ui.InputText("##search", ref searchText, TaskModelValidation.MaximumTitleLength))
        {
            refreshNeeded = true;
        }

        ui.SameLine();
        ui.Text(Text("filter.category"));
        if (ui.Combo("##category-filter", ref categoryFilterIndex, CategoryFilterLabels()))
        {
            refreshNeeded = true;
        }

        ui.SameLine();
        ui.Text(Text("filter.priority"));
        if (ui.Combo("##priority-filter", ref priorityFilterIndex, PriorityFilterLabels()))
        {
            refreshNeeded = true;
        }

        ui.Text(Text("filter.status"));
        if (ui.Combo("##status-filter", ref statusFilterIndex, StatusFilterLabels()))
        {
            refreshNeeded = true;
        }

        ui.SameLine();
        ui.Text(Text("filter.sort"));
        if (ui.Combo("##sort-field", ref sortFieldIndex, SortFieldLabels()))
        {
            refreshNeeded = true;
        }

        ui.SameLine();
        if (ui.Combo("##sort-direction", ref sortDirectionIndex, SortDirectionLabels()))
        {
            refreshNeeded = true;
        }

        if (refreshNeeded)
        {
            QueueRefresh(CreateQuery());
        }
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
        if (editorServerScope is null)
        {
            taskEditorWindow.Hide();
        }

        selectedTaskId = null;
        DrawServerTaskStatus(ui);
        ui.Separator();

        if (ui.BeginChild("server-task-list", 350 * ui.Scale, 0))
        {
            DrawServerTaskLists(ui);
        }

        ui.EndChild();
        ui.SameLine();

        if (ui.BeginChild("server-task-details", 0, 0))
        {
            DrawServerTaskDetails(ui);
        }

        ui.EndChild();
    }

    private void DrawServerTaskStatus(UiDraw ui)
    {
        if (serverTaskSnapshots.State == ServerTaskSnapshotState.Available)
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

        var isOpen = ui.TreeNode($"{heading}##server-{(isShared ? "shared" : "personal")}-tasks");
        ui.SameLine();

        if (CanManageServerScope(isShared) && serverTaskActions.IsAvailable)
        {
            if (ui.SmallButton($"+##new-server-{(isShared ? "shared" : "personal")}-task"))
            {
                OpenNewServerTask(isShared);
            }

            ui.Tooltip(Text("button.new"));
        }

        if (!isOpen)
        {
            return;
        }

        ui.Separator();

        if (tasks.Count == 0)
        {
            ui.TextDisabled(Text("list.empty"));
            ui.TreePop();
            return;
        }

        foreach (var task in tasks)
        {
            var isSelected = selectedServerTaskId == task.Id && selectedServerTaskIsShared == isShared;

            if (CanManageServerScope(isShared) && serverTaskActions.IsAvailable)
            {
                var isCompleted = task.Status == EmberTaskStatus.Completed;

                if (ui.Checkbox($"##server-completed-{task.Id}", ref isCompleted))
                {
                    QueueServerStatusChange(task, isShared, isCompleted);
                }

                ui.SameLine();
            }

            if (ui.Selectable($"{task.Title}##server-{task.Id}", isSelected))
            {
                SelectServerTask(task, isShared);
            }

            DrawServerTaskMetadata(ui, task);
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

        var isOpen = ui.TreeNode($"{heading}##{(isWorld ? "world" : "personal")}-tasks");
        ui.SameLine();

        if (ui.SmallButton($"+##new-{(isWorld ? "world" : "personal")}-task"))
        {
            OpenNewTask(isWorld);
        }

        ui.Tooltip(Text("button.new"));

        if (isOpen)
        {
            ui.Separator();

            if (tasks.Count == 0)
            {
                ui.TextDisabled(Text("list.empty"));
            }
            else
            {
                foreach (var task in tasks)
                {
                    var isSelected = selectedTaskId == task.Id && selectedTaskIsWorld == isWorld;
                    var label = $"{task.Title}##{task.Id}";
                    var isCompleted = task.Status == EmberTaskStatus.Completed;

                    if (ui.Checkbox($"##completed-{task.Id}", ref isCompleted))
                    {
                        QueueCompletionChange(task.Id, isWorld, isCompleted);
                    }

                    ui.SameLine();

                    if (ui.Selectable(label, isSelected))
                    {
                        SelectTask(task, isWorld);
                    }

                    DrawTaskMetadata(ui, task, isWorld);
                }
            }

            ui.TreePop();
        }
    }

    private void DrawTaskDetails(UiDraw ui)
    {
        var selectedTask = SelectedTask;

        ui.Text(Text("detail.heading"));
        ui.Separator();

        if (selectedTask is null)
        {
            ui.TextDisabled(Text("detail.noSelection"));
            return;
        }

        ui.Text(selectedTask.Title);
        ui.TextDisabled($"{StatusText(selectedTask.Status)} · {PriorityText(selectedTask.Priority)} · {CategoryText(selectedTask.Category, selectedTaskIsWorld)}");
        ui.Spacing();
        ui.Text(Text("detail.description"));
        ui.TextWrapped(string.IsNullOrWhiteSpace(selectedTask.Description)
            ? Text("detail.noDescription")
            : selectedTask.Description);
        ui.Spacing();

        if (ui.Button(Text("button.edit")))
        {
            OpenEditorForTask(selectedTask, selectedTaskIsWorld);
        }

        ui.SameLine();

        if (ui.Button(Text("button.delete")))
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

    private void DrawServerTaskDetails(UiDraw ui)
    {
        var selectedTask = SelectedServerTask;

        ui.Text(Text("detail.heading"));
        ui.Separator();

        if (selectedTask is null)
        {
            ui.TextDisabled(Text("detail.noSelection"));
            return;
        }

        ui.Text(selectedTask.Title);
        ui.TextDisabled($"{StatusText(selectedTask.Status)} · {PriorityText(selectedTask.Priority)} · {ServerCategoryText(selectedTask.CategoryId)}");
        ui.Spacing();
        ui.Text(Text("detail.description"));
        ui.TextWrapped(string.IsNullOrWhiteSpace(selectedTask.Description)
            ? Text("detail.noDescription")
            : selectedTask.Description);
        ui.Spacing();

        if (CanManageServerScope(selectedServerTaskIsShared) && serverTaskActions.IsAvailable)
        {
            if (ui.Button(Text("button.edit")))
            {
                OpenServerEditor(selectedTask, selectedServerTaskIsShared);
            }

            ui.SameLine();

            if (ui.Button(Text("button.delete")))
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
            taskEditorWindow.Hide();
            return;
        }

        var editedTask = EditorTask;
        ui.Text(editedTask is null ? Text("editor.newTask") : Text("editor.editTask"));
        ui.Separator();
        ui.Text(Text("editor.title"));
        ui.InputText("##title", ref title, TaskModelValidation.MaximumTitleLength * 4);
        ui.Text(Text("editor.description"));
        ui.InputMultiline("##description", ref description, TaskModelValidation.MaximumDescriptionLength * 4, height: 110 * ui.Scale);
        ui.Text(Text("editor.category"));
        ui.Combo("##category", ref categoryIndex, EditorCategoryLabels());
        DrawCategoryManagement(ui);
        ui.Text(Text("editor.priority"));
        ui.Combo("##priority", ref priorityIndex, PriorityLabels());
        ui.Spacing();

        if (editedTask is null)
        {
            if (ui.Button(Text("button.create")))
            {
                QueueCreate(editorTaskIsWorld);
            }
        }
        else if (ui.Button(Text("button.save")))
        {
            QueueEdit(editedTask.Id, editorTaskIsWorld);
        }

        ui.SameLine();

        if (ui.Button(Text("button.close")))
        {
            taskEditorWindow.Hide();
        }

        if (!string.IsNullOrEmpty(actionError))
        {
            ui.Spacing();
            ui.TextWrapped(actionError);
        }
    }

    private void DrawServerTaskEditor(UiDraw ui)
    {
        if (editorServerScope is not ServerTaskScope scope || !CanManageServerScope(scope == ServerTaskScope.Shared) || !serverTaskActions.IsAvailable)
        {
            taskEditorWindow.Hide();
            return;
        }

        if (ui.KeyPressed(UiKey.Escape, claim: true))
        {
            taskEditorWindow.Hide();
            return;
        }

        var editedTask = EditorServerTask;
        ui.Text(editedTask is null ? Text("editor.newTask") : Text("editor.editTask"));
        ui.Separator();
        ui.Text(Text("editor.title"));
        ui.InputText("##server-title", ref title, TaskModelValidation.MaximumTitleLength * 4);
        ui.Text(Text("editor.description"));
        ui.InputMultiline("##server-description", ref description, TaskModelValidation.MaximumDescriptionLength * 4, height: 110 * ui.Scale);
        ui.Text(Text("editor.category"));
        ui.Combo("##server-category", ref categoryIndex, ServerCategoryLabels());
        ui.Text(Text("editor.priority"));
        ui.Combo("##server-priority", ref priorityIndex, PriorityLabels());
        ui.Spacing();

        if (ui.Button(editedTask is null ? Text("button.create") : Text("button.save")))
        {
            QueueServerAction(
                editedTask is null ? ServerTaskAction.Create : ServerTaskAction.Edit,
                scope == ServerTaskScope.Shared,
                editedTask?.Id ?? Guid.Empty,
                title,
                description,
                ServerEditorCategories[categoryIndex].Id.Value,
                Priorities[priorityIndex]);
        }

        ui.SameLine();

        if (ui.Button(Text("button.close")))
        {
            taskEditorWindow.Hide();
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
            if (categoryFilterIndex > 0 && ActiveCategories[categoryFilterIndex - 1].Id == selectedCategory.Id)
            {
                categoryFilterIndex = 0;
            }

            QueueCategoryAction(editorTaskIsWorld, (manager, catalog) => catalog.Delete(selectedCategory.Id, manager.Snapshot()));
        }
    }

    private void QueueCreate(bool isWorld)
    {
        var draft = CreateDraft();
        var query = CreateQuery();

        QueueTaskAction(isWorld, manager => manager.Create(draft, DateTimeOffset.UtcNow), query);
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
            taskEditorWindow.Hide();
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
        taskEditorWindow.Hide();
        QueueRefresh(CreateQuery());
    }

    private void SelectTask(EmberTask task, bool isWorld)
    {
        selectedTaskId = task.Id;
        selectedTaskIsWorld = isWorld;
        selectedServerTaskId = null;
        scopeIndex = isWorld ? 1 : 0;
        actionError = null;
    }

    private void SelectServerTask(ServerTaskSnapshotTask task, bool isShared)
    {
        selectedServerTaskId = task.Id;
        selectedServerTaskIsShared = isShared;
        selectedTaskId = null;
        actionError = null;
    }

    private void OpenNewTask(bool isWorld)
    {
        editorTaskId = null;
        editorTaskIsWorld = isWorld;
        editorServerTaskId = null;
        editorServerScope = null;
        scopeIndex = isWorld ? 1 : 0;
        title = string.Empty;
        description = string.Empty;
        categoryIndex = 0;
        categoryName = string.Empty;
        priorityIndex = 0;
        actionError = null;
        taskEditorWindow.Title = Text("editor.newTask");
        taskEditorWindow.Show();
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
        taskEditorWindow.Title = Text("editor.editTask");
        taskEditorWindow.Show();
    }

    private void OpenNewServerTask(bool isShared)
    {
        editorTaskId = null;
        editorServerTaskId = null;
        editorServerScope = isShared ? ServerTaskScope.Shared : ServerTaskScope.Personal;
        title = string.Empty;
        description = string.Empty;
        categoryIndex = 0;
        priorityIndex = 0;
        actionError = null;
        taskEditorWindow.Title = Text("editor.newTask");
        taskEditorWindow.Show();
    }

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
        taskEditorWindow.Title = Text("editor.editTask");
        taskEditorWindow.Show();
    }

    private TaskDraft CreateDraft()
    {
        return new TaskDraft(title, description, EditorCategories[categoryIndex].Id, Priorities[priorityIndex]);
    }

    private TaskQuery CreateQuery()
    {
        return new TaskQuery(
            SearchText: searchText,
            Category: categoryFilterIndex == 0 ? null : ActiveCategories[categoryFilterIndex - 1].Id,
            Priority: priorityFilterIndex == 0 ? null : Priorities[priorityFilterIndex - 1],
            Status: statusFilterIndex == 0 ? null : Statuses[statusFilterIndex - 1],
            SortField: SortFields[sortFieldIndex],
            SortDirection: SortDirections[sortDirectionIndex]);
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

    private string[] EditorCategoryLabels() => EditorCategories.Select(CategoryText).ToArray();

    private string[] PriorityLabels() => Priorities.Select(PriorityText).ToArray();

    private string[] ServerCategoryLabels() => ServerEditorCategories.Select(CategoryText).ToArray();

    private string[] CategoryFilterLabels() => [Text("filter.allCategories"), .. ActiveCategories.Select(CategoryText)];

    private string[] PriorityFilterLabels() => [Text("filter.allPriorities"), .. PriorityLabels()];

    private string[] StatusFilterLabels() => [Text("filter.allStatuses"), .. Statuses.Select(StatusText)];

    private string[] SortFieldLabels() => SortFields.Select(sortField => Text($"sort.{sortField.ToString().ToLowerInvariant()}")).ToArray();

    private string[] SortDirectionLabels() => SortDirections.Select(direction => Text($"sort.{direction.ToString().ToLowerInvariant()}")).ToArray();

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

    private void DrawTaskMetadata(UiDraw ui, EmberTask task, bool isWorld)
    {
        ui.TextDisabled(CategoryText(task.Category, isWorld));
        ui.SameLine();
        ui.TextDisabled("·");
        ui.SameLine();
        ui.Text(PriorityTextColor(task.Priority), PriorityText(task.Priority));
    }

    private void DrawServerTaskMetadata(UiDraw ui, ServerTaskSnapshotTask task)
    {
        ui.TextDisabled(StatusText(task.Status));
        ui.SameLine();
        ui.TextDisabled("·");
        ui.SameLine();
        ui.TextDisabled(ServerCategoryText(task.CategoryId));
        ui.SameLine();
        ui.TextDisabled("·");
        ui.SameLine();
        ui.Text(PriorityTextColor(task.Priority), PriorityText(task.Priority));
    }

    private static Color PriorityTextColor(TaskPriority priority) => priority switch
    {
        TaskPriority.Low => new Color(94, 181, 97),
        TaskPriority.High => new Color(218, 83, 78),
        _ => new Color(225, 188, 67)
    };

    private IReadOnlyList<EmberTask> TasksFor(bool isWorld) =>
        isWorld && worldTasks.View.IsAvailable ? worldTasks.View.Tasks : displayedTasks;

    private IReadOnlyList<TaskCategoryDefinition> CategoriesFor(bool isWorld) =>
        isWorld && worldTasks.View.IsAvailable ? worldTasks.View.Categories : categoryCatalog.Snapshot();

    private string Text(string key) => text(key);

    private void EnsureCategorySelection()
    {
        var categories = ActiveCategories;
        categoryIndex = Math.Clamp(categoryIndex, 0, categories.Count - 1);
        categoryFilterIndex = Math.Clamp(categoryFilterIndex, 0, categories.Count);
    }
}
