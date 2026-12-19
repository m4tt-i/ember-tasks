using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Connects one task manager to one explicitly selected storage scope.
/// </summary>
/// <remarks>
/// A coordinator does not choose a scope and never transfers tasks between coordinators. Callers must inspect a failed
/// load result before allowing edits, so corrupted data can never be overwritten by an empty collection.
/// </remarks>
internal sealed class TaskPersistenceCoordinator : IDisposable
{
    private readonly TaskManager taskManager;
    private readonly ITaskStorage storage;
    private IReadOnlyList<EmberTask> persistedTasks = [];
    private bool canSave;

    /// <summary>
    /// Initializes a coordinator for one manager and one storage scope.
    /// </summary>
    public TaskPersistenceCoordinator(TaskManager taskManager, ITaskStorage storage)
    {
        this.taskManager = taskManager ?? throw new ArgumentNullException(nameof(taskManager));
        this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        taskManager.TaskChanged += OnTaskChanged;
    }

    /// <summary>
    /// Loads valid storage data into the manager and enables later writes for this scope.
    /// </summary>
    public TaskStorageLoadResult Load()
    {
        var result = storage.Load();

        if (!result.CanRestore)
        {
            return result;
        }

        taskManager.ReplaceAll(result.Tasks);
        persistedTasks = taskManager.Snapshot();
        canSave = true;
        return result;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        taskManager.TaskChanged -= OnTaskChanged;
    }

    private void OnTaskChanged(object? sender, TaskChangedEventArgs eventArgs)
    {
        if (!canSave)
        {
            return;
        }

        var currentTasks = taskManager.Snapshot();

        try
        {
            storage.Save(currentTasks);
            persistedTasks = currentTasks;
        }
        catch
        {
            taskManager.ReplaceAll(persistedTasks);
            throw;
        }
    }
}
