namespace EmberTasks.Core.Tasks;

/// <summary>
/// Performs framework-independent task operations against an in-memory task collection.
/// </summary>
/// <remarks>
/// This type deliberately owns no persistence, permissions, synchronization, or task scope. Later layers will provide
/// those concerns while reusing the validation and operation rules defined here.
/// </remarks>
internal sealed class TaskManager
{
    /// <summary>The number of personal tasks one player may keep on a server, including completed ones.</summary>
    public const int MaximumPersonalServerTasks = 200;

    private readonly Dictionary<EmberTaskId, EmberTask> tasks = [];
    private readonly int maximumTaskCount;

    /// <summary>
    /// Initializes an empty collection.
    /// </summary>
    /// <param name="maximumTaskCount">
    /// The size at which new tasks are refused. Restoring a larger, older collection always remains possible.
    /// </param>
    public TaskManager(int maximumTaskCount = int.MaxValue)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumTaskCount);
        this.maximumTaskCount = maximumTaskCount;
    }

    /// <summary>
    /// Raised after a task changes the in-memory collection.
    /// </summary>
    public event EventHandler<TaskChangedEventArgs>? TaskChanged;

    /// <summary>
    /// Creates a task in the initial open state.
    /// </summary>
    public EmberTask Create(TaskDraft draft, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(draft);

        if (tasks.Count >= maximumTaskCount)
        {
            throw new TaskRefusedException(
                TaskRefusal.LimitReached,
                $"The collection cannot contain more than {maximumTaskCount} tasks.");
        }

        var task = EmberTask.Create(
            draft.Title,
            draft.Description,
            draft.Category,
            draft.Priority,
            createdAt);

        tasks.Add(task.Id, task);
        RaiseTaskChanged(TaskChangeKind.Created, task);
        return task;
    }

    /// <summary>
    /// Returns a task with the supplied identifier.
    /// </summary>
    public EmberTask Get(EmberTaskId id)
    {
        return tasks.TryGetValue(id, out var task)
            ? task
            : throw new KeyNotFoundException($"The task '{id}' does not exist.");
    }

    /// <summary>
    /// Updates the editable fields of an existing task.
    /// </summary>
    public EmberTask Edit(EmberTaskId id, TaskDraft draft, DateTimeOffset modifiedAt)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var currentTask = Get(id);
        var updatedTask = currentTask.Update(draft, modifiedAt);

        if (ReferenceEquals(currentTask, updatedTask))
        {
            return currentTask;
        }

        tasks[id] = updatedTask;
        RaiseTaskChanged(TaskChangeKind.Edited, updatedTask);
        return updatedTask;
    }

    /// <summary>
    /// Changes only the title and keeps the current value of every other field.
    /// </summary>
    /// <remarks>
    /// Callers may have an outdated view of the task. Changing one field prevents them from undoing another player's
    /// change to a different field.
    /// </remarks>
    public EmberTask Rename(EmberTaskId id, string title, DateTimeOffset modifiedAt)
    {
        ArgumentNullException.ThrowIfNull(title);
        var task = Get(id);
        return Edit(id, new TaskDraft(title, task.Description, task.Category, task.Priority), modifiedAt);
    }

    /// <summary>
    /// Changes only the priority and keeps the current value of every other field.
    /// </summary>
    /// <inheritdoc cref="Rename" path="/remarks" />
    public EmberTask ChangePriority(EmberTaskId id, TaskPriority priority, DateTimeOffset modifiedAt)
    {
        var task = Get(id);
        return Edit(id, new TaskDraft(task.Title, task.Description, task.Category, priority), modifiedAt);
    }

    /// <summary>
    /// Marks an open or in-progress task as completed.
    /// </summary>
    public EmberTask Complete(EmberTaskId id, DateTimeOffset modifiedAt)
    {
        var currentTask = Get(id);

        if (currentTask.Status is not (EmberTaskStatus.Open or EmberTaskStatus.InProgress))
        {
            throw new TaskRefusedException(TaskRefusal.StateChanged, "Only open or in-progress tasks can be completed.");
        }

        var completedTask = currentTask.ChangeStatus(EmberTaskStatus.Completed, modifiedAt);
        tasks[id] = completedTask;
        RaiseTaskChanged(TaskChangeKind.Completed, completedTask);
        return completedTask;
    }

    /// <summary>
    /// Returns a completed task to the open state.
    /// </summary>
    public EmberTask Reopen(EmberTaskId id, DateTimeOffset modifiedAt)
    {
        var currentTask = Get(id);

        if (currentTask.Status != EmberTaskStatus.Completed)
        {
            throw new TaskRefusedException(TaskRefusal.StateChanged, "Only completed tasks can be reopened.");
        }

        var reopenedTask = currentTask.ChangeStatus(EmberTaskStatus.Open, modifiedAt);
        tasks[id] = reopenedTask;
        RaiseTaskChanged(TaskChangeKind.Reopened, reopenedTask);
        return reopenedTask;
    }

    /// <summary>
    /// Removes a task from the in-memory collection.
    /// </summary>
    public EmberTask Delete(EmberTaskId id)
    {
        var task = Get(id);
        tasks.Remove(id);
        RaiseTaskChanged(TaskChangeKind.Deleted, task);
        return task;
    }

    /// <summary>
    /// Returns a snapshot of tasks that match the supplied query.
    /// </summary>
    public IReadOnlyList<EmberTask> Query(TaskQuery? query = null)
    {
        var effectiveQuery = query ?? new TaskQuery();
        ValidateQuery(effectiveQuery);

        var searchText = effectiveQuery.SearchText?.Trim();
        var filteredTasks = tasks.Values.Where(task => Matches(task, effectiveQuery, searchText));

        return Sort(filteredTasks, effectiveQuery).ToList();
    }

    /// <summary>
    /// Returns a stable snapshot for persistence without applying a user-facing query or sort order.
    /// </summary>
    public IReadOnlyList<EmberTask> Snapshot()
    {
        return tasks.Values.OrderBy(task => task.Id.Value).ToList();
    }

    /// <summary>
    /// Replaces the in-memory collection with validated data loaded from a storage adapter.
    /// </summary>
    /// <remarks>
    /// Loading is intentionally silent: restoring persisted state is not a user operation and must not trigger a write.
    /// </remarks>
    public void ReplaceAll(IEnumerable<EmberTask> restoredTasks)
    {
        ArgumentNullException.ThrowIfNull(restoredTasks);

        var replacement = new Dictionary<EmberTaskId, EmberTask>();

        foreach (var task in restoredTasks)
        {
            ArgumentNullException.ThrowIfNull(task);

            if (!replacement.TryAdd(task.Id, task))
            {
                throw new ArgumentException($"The restored tasks contain duplicate identifier '{task.Id}'.", nameof(restoredTasks));
            }
        }

        tasks.Clear();

        foreach (var pair in replacement)
        {
            tasks.Add(pair.Key, pair.Value);
        }
    }

    private static bool Matches(EmberTask task, TaskQuery query, string? searchText)
    {
        if (query.Category.HasValue && task.Category != query.Category.Value)
        {
            return false;
        }

        if (query.Priority.HasValue && task.Priority != query.Priority.Value)
        {
            return false;
        }

        if (query.Status.HasValue && task.Status != query.Status.Value)
        {
            return false;
        }

        return string.IsNullOrEmpty(searchText)
            || task.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || task.Description?.Contains(searchText, StringComparison.OrdinalIgnoreCase) == true;
    }

    private static IOrderedEnumerable<EmberTask> Sort(IEnumerable<EmberTask> tasks, TaskQuery query)
    {
        var descending = query.SortDirection == TaskSortDirection.Descending;

        return query.SortField switch
        {
            TaskSortField.CreatedAt => descending
                ? tasks.OrderByDescending(task => task.CreatedAt).ThenBy(task => task.Id.Value)
                : tasks.OrderBy(task => task.CreatedAt).ThenBy(task => task.Id.Value),
            TaskSortField.ModifiedAt => descending
                ? tasks.OrderByDescending(task => task.ModifiedAt).ThenBy(task => task.Id.Value)
                : tasks.OrderBy(task => task.ModifiedAt).ThenBy(task => task.Id.Value),
            TaskSortField.Title => descending
                ? tasks.OrderByDescending(task => task.Title, StringComparer.OrdinalIgnoreCase).ThenBy(task => task.Id.Value)
                : tasks.OrderBy(task => task.Title, StringComparer.OrdinalIgnoreCase).ThenBy(task => task.Id.Value),
            TaskSortField.Priority => descending
                ? tasks.OrderByDescending(task => task.Priority).ThenBy(task => task.Id.Value)
                : tasks.OrderBy(task => task.Priority).ThenBy(task => task.Id.Value),
            _ => throw new ArgumentOutOfRangeException(nameof(query.SortField), query.SortField, "The sort field is not supported.")
        };
    }

    private static void ValidateQuery(TaskQuery query)
    {
        if (query.Category.HasValue)
        {
            TaskModelValidation.ValidateCategoryId(query.Category.Value, nameof(query.Category));
        }

        if (query.Priority.HasValue)
        {
            TaskModelValidation.ValidateEnum(query.Priority.Value, nameof(query.Priority));
        }

        if (query.Status.HasValue)
        {
            TaskModelValidation.ValidateEnum(query.Status.Value, nameof(query.Status));
        }

        TaskModelValidation.ValidateEnum(query.SortField, nameof(query.SortField));
        TaskModelValidation.ValidateEnum(query.SortDirection, nameof(query.SortDirection));
    }

    private void RaiseTaskChanged(TaskChangeKind kind, EmberTask task)
    {
        TaskChanged?.Invoke(this, new TaskChangedEventArgs(kind, task));
    }
}
