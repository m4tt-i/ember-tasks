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
    private TaskPersistenceCoordinator? persistence;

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
        var coordinator = new TaskPersistenceCoordinator(manager, new WorldTaskStorage());
        var loadResult = coordinator.Load();

        if (!loadResult.CanRestore)
        {
            coordinator.Dispose();
            return;
        }

        taskManager = manager;
        persistence = coordinator;
        view = new WorldTaskView(true, manager.Query(), false);
    }

    /// <summary>
    /// Stops exposing the current world's data when its host is stopping.
    /// </summary>
    public void Deactivate()
    {
        persistence?.Dispose();
        persistence = null;
        taskManager = null;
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

        view = new WorldTaskView(true, taskManager.Query(query), false);
    }

    /// <summary>
    /// Applies one task operation and then publishes the matching task view.
    /// </summary>
    /// <returns><see langword="true"/> when the operation and persistence succeeded.</returns>
    public bool TryApply(Action<TaskManager> operation, TaskQuery query)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(query);

        if (taskManager is null)
        {
            view = WorldTaskView.Unavailable;
            return false;
        }

        try
        {
            operation(taskManager);
            view = new WorldTaskView(true, taskManager.Query(query), false);
            return true;
        }
        catch (Exception)
        {
            // The persistence coordinator restores its last saved snapshot before rethrowing a write failure.
            view = new WorldTaskView(true, taskManager.Query(query), true);
            return false;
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
internal sealed record WorldTaskView(bool IsAvailable, IReadOnlyList<EmberTask> Tasks, bool LastActionFailed)
{
    /// <summary>
    /// Gets the state used while no hosted world is available to the client.
    /// </summary>
    public static WorldTaskView Unavailable { get; } = new(false, [], false);
}
