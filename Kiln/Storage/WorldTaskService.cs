using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;

namespace EmberTasks.Kiln.Storage;

/// <summary>
/// Owns the task collection stored in the currently hosted world.
/// </summary>
/// <remarks>
/// All methods that mutate or query the manager must run on Kiln's server tick thread. The published view is immutable
/// and may be read by the client UI thread without accessing Kiln world data directly.
/// </remarks>
internal sealed class WorldTaskService : IDisposable
{
    private volatile WorldTaskView view = WorldTaskView.Unavailable;
    private TaskManager? taskManager;
    private TaskCategoryCatalog? categoryCatalog;
    private TaskPersistenceCoordinator? persistence;

    /// <summary>
    /// Raised after the shared task collection was changed and safely persisted.
    /// </summary>
    public event Action? TasksChanged;

    /// <summary>
    /// Gets the latest immutable view that can safely be read outside the server tick thread.
    /// </summary>
    public WorldTaskView View => view;

    /// <summary>
    /// Loads the task collection for the current world after Kiln has made world data available.
    /// </summary>
    public void Activate()
    {
        Deactivate();

        var manager = new TaskManager();
        var catalog = new TaskCategoryCatalog();
        var coordinator = new TaskPersistenceCoordinator(manager, catalog, new WorldTaskStorage());
        var loadResult = coordinator.Load();

        if (!loadResult.CanRestore)
        {
            coordinator.Dispose();
            return;
        }

        taskManager = manager;
        categoryCatalog = catalog;
        persistence = coordinator;
        view = new WorldTaskView(true, manager.Query(), catalog.Snapshot(), false);
    }

    /// <summary>
    /// Stops exposing the current world's data when its host is stopping.
    /// </summary>
    public void Deactivate()
    {
        persistence?.Dispose();
        persistence = null;
        taskManager = null;
        categoryCatalog = null;
        view = WorldTaskView.Unavailable;
    }

    /// <summary>
    /// Refreshes the UI-facing task view using the supplied criteria.
    /// </summary>
    public void Refresh(TaskQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (taskManager is null)
        {
            return;
        }

        view = new WorldTaskView(true, taskManager.Query(query), categoryCatalog!.Snapshot(), false);
    }

    /// <summary>
    /// Returns tasks matching the supplied criteria while running on the server tick thread.
    /// </summary>
    /// <remarks>
    /// Command adapters use this method instead of the UI-facing view so a command query never changes the client UI's
    /// selected filter.
    /// </remarks>
    public IReadOnlyList<EmberTask> Query(TaskQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return taskManager?.Query(query) ?? [];
    }

    /// <summary>
    /// Applies one task operation and then publishes the matching task view.
    /// </summary>
    /// <returns>Success only when the operation and persistence succeeded; otherwise the reason.</returns>
    public TaskOperationResult Apply(Action<TaskManager> operation, TaskQuery query)
    {
        ArgumentNullException.ThrowIfNull(operation);
        return Apply((manager, _) => operation(manager), query);
    }

    /// <summary>
    /// Applies one task or category operation and then publishes the matching task and category view.
    /// </summary>
    /// <returns>Success only when the operation and persistence succeeded; otherwise the reason.</returns>
    public TaskOperationResult Apply(Action<TaskManager, TaskCategoryCatalog> operation, TaskQuery query)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(query);

        if (taskManager is null)
        {
            view = WorldTaskView.Unavailable;
            return new TaskOperationResult(TaskRefusal.StorageFailed);
        }

        try
        {
            operation(taskManager, categoryCatalog!);
            view = new WorldTaskView(true, taskManager.Query(query), categoryCatalog!.Snapshot(), false);
            TasksChanged?.Invoke();
            return TaskOperationResult.Success;
        }
        catch (Exception exception)
        {
            // The persistence coordinator restores its last saved snapshot before rethrowing a write failure.
            view = new WorldTaskView(true, taskManager.Query(query), categoryCatalog!.Snapshot(), true);
            return TaskOperationResult.FromException(exception);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Deactivate();
    }
}

/// <summary>
/// Contains the immutable world-task state visible to the client window.
/// </summary>
internal sealed record WorldTaskView(
    bool IsAvailable,
    IReadOnlyList<EmberTask> Tasks,
    IReadOnlyList<TaskCategoryDefinition> Categories,
    bool LastActionFailed)
{
    /// <summary>
    /// Gets the state used while no hosted world is available to the client.
    /// </summary>
    public static WorldTaskView Unavailable { get; } = new(false, [], [], false);
}
