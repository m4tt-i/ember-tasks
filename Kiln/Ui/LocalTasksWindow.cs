using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using Kiln;
using KilnUi = Kiln.Ui;

namespace EmberTasks.Kiln.Ui;

/// <summary>
/// Provides the client-only window for managing locally stored Ember Tasks.
/// </summary>
/// <remarks>
/// Rendering reads immutable task snapshots. Changes are posted to the client main thread, where the task manager and
/// local storage coordinator are owned, so rendering never performs file I/O or mutates task data.
/// </remarks>
internal sealed class LocalTasksWindow : IDisposable
{
    private static readonly TaskCategory[] Categories = Enum.GetValues<TaskCategory>();
    private static readonly TaskPriority[] Priorities = Enum.GetValues<TaskPriority>();
    private static readonly EmberTaskStatus[] Statuses = Enum.GetValues<EmberTaskStatus>();
    private static readonly TaskSortField[] SortFields = Enum.GetValues<TaskSortField>();
    private static readonly TaskSortDirection[] SortDirections = Enum.GetValues<TaskSortDirection>();

    private readonly Func<string, string> text;
    private readonly TaskManager taskManager = new();
    private readonly TaskPersistenceCoordinator persistence;
    private readonly UiWindow window;
    private readonly KeyBinding openBinding;

    private volatile IReadOnlyList<EmberTask> displayedTasks = [];
    private TaskStorageLoadResult loadResult;
    private EmberTaskId? selectedTaskId;
    private string title = string.Empty;
    private string description = string.Empty;
    private int categoryIndex;
    private int priorityIndex;
    private string searchText = string.Empty;
    private int categoryFilterIndex;
    private int priorityFilterIndex;
    private int statusFilterIndex;
    private int sortFieldIndex;
    private int sortDirectionIndex = 1;
    private volatile string? actionError;

    /// <summary>
    /// Initializes the local task window and loads the private task collection for this client installation.
    /// </summary>
    public LocalTasksWindow(string dataDirectory, Func<string, string> text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        this.text = text ?? throw new ArgumentNullException(nameof(text));

        persistence = new TaskPersistenceCoordinator(taskManager, new LocalTaskStorage(dataDirectory));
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
        ui.Text($"{Text("list.tasks")}: {displayedTasks.Count}");
        ui.Separator();

        if (displayedTasks.Count == 0)
        {
            ui.TextDisabled(Text("list.empty"));
            return;
        }

        foreach (var task in displayedTasks)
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
        var selectedTask = selectedTaskId.HasValue
            ? displayedTasks.FirstOrDefault(task => task.Id == selectedTaskId.Value)
            : null;

        ui.Text(selectedTask is null ? Text("editor.newTask") : Text("editor.editTask"));
        ui.Separator();

        ui.Text(Text("editor.title"));
        ui.InputText("##title", ref title, TaskModelValidation.MaximumTitleLength * 4);
        ui.Text(Text("editor.description"));
        ui.InputMultiline("##description", ref description, TaskModelValidation.MaximumDescriptionLength * 4, height: 110 * ui.Scale);
        ui.Text(Text("editor.category"));
        ui.Combo("##category", ref categoryIndex, CategoryLabels());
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
    }

    private void QueueCreate()
    {
        var draft = CreateDraft();
        var query = CreateQuery();

        Client.Post(() =>
            RunTaskAction(() => taskManager.Create(draft, DateTimeOffset.UtcNow), query));
    }

    private void QueueEdit(EmberTaskId id)
    {
        var draft = CreateDraft();
        var query = CreateQuery();

        Client.Post(() =>
            RunTaskAction(() => taskManager.Edit(id, draft, DateTimeOffset.UtcNow), query));
    }

    private void QueueComplete(EmberTaskId id)
    {
        var query = CreateQuery();

        Client.Post(() =>
            RunTaskAction(() => taskManager.Complete(id, DateTimeOffset.UtcNow), query));
    }

    private void QueueReopen(EmberTaskId id)
    {
        var query = CreateQuery();

        Client.Post(() =>
            RunTaskAction(() => taskManager.Reopen(id, DateTimeOffset.UtcNow), query));
    }

    private void QueueDelete(EmberTaskId id)
    {
        var query = CreateQuery();

        Client.Post(() =>
            RunTaskAction(() => taskManager.Delete(id), query));
    }

    private void QueueRefresh(TaskQuery query)
    {
        Client.Post(() => RefreshDisplayedTasks(query));
    }

    private void RunTaskAction(Action action, TaskQuery query)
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

    private void SelectTask(EmberTask task)
    {
        selectedTaskId = task.Id;
        title = task.Title;
        description = task.Description ?? string.Empty;
        categoryIndex = Array.IndexOf(Categories, task.Category);
        priorityIndex = Array.IndexOf(Priorities, task.Priority);
        actionError = null;
    }

    private void ClearEditor()
    {
        selectedTaskId = null;
        title = string.Empty;
        description = string.Empty;
        categoryIndex = 0;
        priorityIndex = 0;
        actionError = null;
    }

    private TaskDraft CreateDraft()
    {
        return new TaskDraft(title, description, Categories[categoryIndex], Priorities[priorityIndex]);
    }

    private TaskQuery CreateQuery()
    {
        return new TaskQuery(
            SearchText: searchText,
            Category: categoryFilterIndex == 0 ? null : Categories[categoryFilterIndex - 1],
            Priority: priorityFilterIndex == 0 ? null : Priorities[priorityFilterIndex - 1],
            Status: statusFilterIndex == 0 ? null : Statuses[statusFilterIndex - 1],
            SortField: SortFields[sortFieldIndex],
            SortDirection: SortDirections[sortDirectionIndex]);
    }

    private string[] CategoryLabels() => Categories.Select(CategoryText).ToArray();

    private string[] PriorityLabels() => Priorities.Select(PriorityText).ToArray();

    private string[] CategoryFilterLabels() => [Text("filter.allCategories"), .. CategoryLabels()];

    private string[] PriorityFilterLabels() => [Text("filter.allPriorities"), .. PriorityLabels()];

    private string[] StatusFilterLabels() => [Text("filter.allStatuses"), .. Statuses.Select(StatusText)];

    private string[] SortFieldLabels() => SortFields.Select(sortField => Text($"sort.{sortField.ToString().ToLowerInvariant()}")).ToArray();

    private string[] SortDirectionLabels() => SortDirections.Select(direction => Text($"sort.{direction.ToString().ToLowerInvariant()}")).ToArray();

    private string CategoryText(TaskCategory category) => Text($"category.{category.ToString().ToLowerInvariant()}");

    private string PriorityText(TaskPriority priority) => Text($"priority.{priority.ToString().ToLowerInvariant()}");

    private string StatusText(EmberTaskStatus status) => Text($"status.{status.ToString().ToLowerInvariant()}");

    private string Text(string key) => text(key);
}
