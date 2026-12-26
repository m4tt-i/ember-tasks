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
    private readonly TaskCategoryCatalog categoryCatalog;
    private readonly ITaskStorage storage;
    private TaskCollectionSnapshot persistedSnapshot = TaskCollectionSnapshot.Empty;
    private bool canSave;

    /// <summary>
    /// Initializes a coordinator for one manager and one storage scope.
    /// </summary>
    public TaskPersistenceCoordinator(TaskManager taskManager, TaskCategoryCatalog categoryCatalog, ITaskStorage storage)
    {
        this.taskManager = taskManager ?? throw new ArgumentNullException(nameof(taskManager));
        this.categoryCatalog = categoryCatalog ?? throw new ArgumentNullException(nameof(categoryCatalog));
        this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        taskManager.TaskChanged += OnTaskChanged;
        categoryCatalog.CategoriesChanged += OnCategoriesChanged;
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

        categoryCatalog.ReplaceCustom(result.CustomCategories);
        taskManager.ReplaceAll(result.Tasks);
        persistedSnapshot = Snapshot();
        canSave = true;
        return result;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        taskManager.TaskChanged -= OnTaskChanged;
        categoryCatalog.CategoriesChanged -= OnCategoriesChanged;
    }

    private void OnTaskChanged(object? sender, TaskChangedEventArgs eventArgs)
    {
        if (!canSave)
        {
            return;
        }

        PersistOrRestore();
    }

    private void OnCategoriesChanged(object? sender, EventArgs eventArgs)
    {
        if (!canSave)
        {
            return;
        }

        PersistOrRestore();
    }

    private void PersistOrRestore()
    {
        var currentSnapshot = Snapshot();

        try
        {
            storage.Save(currentSnapshot);
            persistedSnapshot = currentSnapshot;
        }
        catch (Exception exception)
        {
            categoryCatalog.ReplaceCustom(persistedSnapshot.CustomCategories);
            taskManager.ReplaceAll(persistedSnapshot.Tasks);
            throw new TaskRefusedException(TaskRefusal.StorageFailed, "The task collection could not be saved.", exception);
        }
    }

    private TaskCollectionSnapshot Snapshot() => new(taskManager.Snapshot(), categoryCatalog.CustomSnapshot());
}
