using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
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
    private readonly Action<Action> postToServer;
    private readonly UiWindow window;
    private readonly KeyBinding openBinding;

    private volatile IReadOnlyList<EmberTask> displayedTasks = [];
    private TaskStorageLoadResult loadResult;
    private EmberTaskId? selectedTaskId;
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
    private volatile string? actionError;

    /// <summary>
    /// Initializes the task window and loads the private task collection for this client installation.
    /// </summary>
    public LocalTasksWindow(
        string dataDirectory,
        Func<string, string> text,
        WorldTaskService worldTasks,
        Action<Action> postToServer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        this.text = text ?? throw new ArgumentNullException(nameof(text));
        this.worldTasks = worldTasks ?? throw new ArgumentNullException(nameof(worldTasks));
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
                Width = 760,
                Height = 560,
                Position = (0.5f, 0.5f),
                FirstUsePivot = (0.5f, 0.5f),
                PlacementId = "local-tasks",
                RememberPlacement = true,
                Style = UiStyle.Player
            });
#pragma warning restore KILN150

        openBinding = KeyBindings.Register(
            "ember-tasks.open-local-tasks",
            "Alt+Q",
            window.Toggle,
            Text("key.openLocalTasks"),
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

        EnsureAvailableScope();
        EnsureCategorySelection();
        DrawScopeSelector(ui);
        DrawFilters(ui);
        ui.Separator();

        if (ui.BeginChild("task-list", 310 * ui.Scale, 0))
        {
            DrawTaskList(ui);
        }

        ui.EndChild();
        ui.SameLine();

        if (ui.BeginChild("task-editor", 0, 0))
        {
            DrawTaskEditor(ui);
        }

        ui.EndChild();
    }

    private void DrawScopeSelector(UiDraw ui)
    {
        if (!worldTasks.View.IsAvailable)
        {
            return;
        }

        ui.Text(Text("scope.label"));

        if (!ui.Combo("##task-scope", ref scopeIndex, ScopeLabels()))
        {
            return;
        }

        ClearEditor();
        QueueRefresh(CreateQuery());
    }

    private void DrawFilters(UiDraw ui)
    {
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

    private void DrawTaskList(UiDraw ui)
    {
        var activeTasks = ActiveTasks;

        ui.Text($"{Text("list.tasks")}: {activeTasks.Count}");
        ui.Separator();

        if (activeTasks.Count == 0)
        {
            ui.TextDisabled(Text("list.empty"));
            return;
        }

        foreach (var task in activeTasks)
        {
            var isSelected = selectedTaskId == task.Id;
            var label = $"{task.Title}##{task.Id}";

            if (ui.Selectable(label, isSelected))
            {
                SelectTask(task);
            }

            ui.TextDisabled($"{StatusText(task.Status)} · {CategoryText(task.Category)} · {PriorityText(task.Priority)}");
        }
    }

    private void DrawTaskEditor(UiDraw ui)
    {
        var activeTasks = ActiveTasks;
        var selectedTask = selectedTaskId.HasValue
            ? activeTasks.FirstOrDefault(task => task.Id == selectedTaskId.Value)
            : null;

        ui.Text(selectedTask is null ? Text("editor.newTask") : Text("editor.editTask"));
        ui.Separator();

        ui.Text(Text("editor.title"));
        ui.InputText("##title", ref title, TaskModelValidation.MaximumTitleLength * 4);
        ui.Text(Text("editor.description"));
        ui.InputMultiline("##description", ref description, TaskModelValidation.MaximumDescriptionLength * 4, height: 110 * ui.Scale);
        ui.Text(Text("editor.category"));
        ui.Combo("##category", ref categoryIndex, CategoryLabels());
        DrawCategoryManagement(ui);
        ui.Text(Text("editor.priority"));
        ui.Combo("##priority", ref priorityIndex, PriorityLabels());
        ui.Spacing();

        if (selectedTask is null)
        {
            if (ui.Button(Text("button.create")))
            {
                QueueCreate();
            }
        }
        else
        {
            if (ui.Button(Text("button.save")))
            {
                QueueEdit(selectedTask.Id);
            }

            ui.SameLine();

            if (selectedTask.Status == EmberTaskStatus.Completed)
            {
                if (ui.Button(Text("button.reopen")))
                {
                    QueueReopen(selectedTask.Id);
                }
            }
            else if (ui.Button(Text("button.complete")))
            {
                QueueComplete(selectedTask.Id);
            }

            ui.SameLine();

            if (ui.Button(Text("button.delete")))
            {
                QueueDelete(selectedTask.Id);
            }
        }

        ui.SameLine();

        if (ui.Button(Text("button.new")))
        {
            ClearEditor();
        }

        if (!string.IsNullOrEmpty(actionError))
        {
            ui.Spacing();
            ui.TextWrapped(actionError);
        }
        else if (IsWorldScope && worldTasks.View.LastActionFailed)
        {
            ui.Spacing();
            ui.TextWrapped(Text("error.operationFailed"));
        }
    }

    private void DrawCategoryManagement(UiDraw ui)
    {
        var categories = ActiveCategories;
        var selectedCategory = categories[categoryIndex];

        ui.Text(Text("categoryManagement.label"));
        ui.InputText("##category-name", ref categoryName, 48);

        if (ui.Button(Text("button.addCategory")))
        {
            QueueCategoryAction((_, catalog) => catalog.Create(categoryName));
        }

        if (selectedCategory.IsBuiltIn)
        {
            return;
        }

        ui.SameLine();
        if (ui.Button(Text("button.renameCategory")))
        {
            QueueCategoryAction((_, catalog) => catalog.Rename(selectedCategory.Id, categoryName));
        }

        ui.SameLine();
        if (ui.Button(Text("button.deleteCategory")))
        {
            if (categoryFilterIndex > 0 && ActiveCategories[categoryFilterIndex - 1].Id == selectedCategory.Id)
            {
                categoryFilterIndex = 0;
            }

            QueueCategoryAction((manager, catalog) => catalog.Delete(selectedCategory.Id, manager.Snapshot()));
        }
    }

    private void QueueCreate()
    {
        var draft = CreateDraft();
        var query = CreateQuery();

        QueueTaskAction(manager => manager.Create(draft, DateTimeOffset.UtcNow), query);
    }

    private void QueueEdit(EmberTaskId id)
    {
        var draft = CreateDraft();
        var query = CreateQuery();

        QueueTaskAction(manager => manager.Edit(id, draft, DateTimeOffset.UtcNow), query);
    }

    private void QueueComplete(EmberTaskId id)
    {
        var query = CreateQuery();

        QueueTaskAction(manager => manager.Complete(id, DateTimeOffset.UtcNow), query);
    }

    private void QueueReopen(EmberTaskId id)
    {
        var query = CreateQuery();

        QueueTaskAction(manager => manager.Reopen(id, DateTimeOffset.UtcNow), query);
    }

    private void QueueDelete(EmberTaskId id)
    {
        var query = CreateQuery();

        QueueTaskAction(manager => manager.Delete(id), query);
    }

    private void QueueRefresh(TaskQuery query)
    {
        if (IsWorldScope)
        {
            postToServer(() => worldTasks.Refresh(query));
            return;
        }

        Client.Post(() => RefreshDisplayedTasks(query));
    }

    private void QueueTaskAction(Action<TaskManager> operation, TaskQuery query)
    {
        if (IsWorldScope)
        {
            postToServer(() => worldTasks.TryApply(operation, query));
            return;
        }

        Client.Post(() => RunLocalTaskAction(() => operation(taskManager), query));
    }

    private void QueueCategoryAction(Action<TaskManager, TaskCategoryCatalog> operation)
    {
        var query = CreateQuery();

        if (IsWorldScope)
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
        ClearEditor();
        QueueRefresh(CreateQuery());
    }

    private void SelectTask(EmberTask task)
    {
        selectedTaskId = task.Id;
        title = task.Title;
        description = task.Description ?? string.Empty;
        categoryIndex = ActiveCategories.ToList().FindIndex(category => category.Id == task.Category);
        priorityIndex = Array.IndexOf(Priorities, task.Priority);
        actionError = null;
    }

    private void ClearEditor()
    {
        selectedTaskId = null;
        title = string.Empty;
        description = string.Empty;
        categoryIndex = 0;
        categoryName = string.Empty;
        priorityIndex = 0;
        actionError = null;
    }

    private TaskDraft CreateDraft()
    {
        return new TaskDraft(title, description, ActiveCategories[categoryIndex].Id, Priorities[priorityIndex]);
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

    private IReadOnlyList<EmberTask> ActiveTasks => IsWorldScope ? worldTasks.View.Tasks : displayedTasks;

    private IReadOnlyList<TaskCategoryDefinition> ActiveCategories =>
        IsWorldScope ? worldTasks.View.Categories : categoryCatalog.Snapshot();

    private bool IsWorldScope => scopeIndex == 1 && worldTasks.View.IsAvailable;

    private string[] ScopeLabels() => [Text("scope.local"), Text("scope.world")];

    private string[] CategoryLabels() => ActiveCategories.Select(CategoryText).ToArray();

    private string[] PriorityLabels() => Priorities.Select(PriorityText).ToArray();

    private string[] CategoryFilterLabels() => [Text("filter.allCategories"), .. CategoryLabels()];

    private string[] PriorityFilterLabels() => [Text("filter.allPriorities"), .. PriorityLabels()];

    private string[] StatusFilterLabels() => [Text("filter.allStatuses"), .. Statuses.Select(StatusText)];

    private string[] SortFieldLabels() => SortFields.Select(sortField => Text($"sort.{sortField.ToString().ToLowerInvariant()}")).ToArray();

    private string[] SortDirectionLabels() => SortDirections.Select(direction => Text($"sort.{direction.ToString().ToLowerInvariant()}")).ToArray();

    private string CategoryText(TaskCategoryDefinition category) => category.IsBuiltIn
        ? Text($"category.{category.Id.Value}")
        : category.Name;

    private string CategoryText(TaskCategoryId categoryId) => CategoryText(ActiveCategories.FirstOrDefault(category => category.Id == categoryId)
        ?? new TaskCategoryDefinition(categoryId, categoryId.Value, false));

    private string PriorityText(TaskPriority priority) => Text($"priority.{priority.ToString().ToLowerInvariant()}");

    private string StatusText(EmberTaskStatus status) => Text($"status.{status.ToString().ToLowerInvariant()}");

    private string Text(string key) => text(key);

    private void EnsureCategorySelection()
    {
        var categories = ActiveCategories;
        categoryIndex = Math.Clamp(categoryIndex, 0, categories.Count - 1);
        categoryFilterIndex = Math.Clamp(categoryFilterIndex, 0, categories.Count);
    }
}
