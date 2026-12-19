using EmberTasks.Core.Server;
using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;

namespace EmberTasks.Kiln.Storage;

/// <summary>
/// Owns loaded personal server-task collections while one server world is active.
/// </summary>
/// <remarks>
/// All methods run on the server tick thread. This service deliberately exposes no client or command entry point: later
/// command and server-window adapters must obtain a verified owner from Kiln before they call it.
/// </remarks>
internal sealed class PersonalServerTaskService : IDisposable
{
    private readonly Dictionary<ServerTaskOwner, PersonalTaskCollection> collections = [];
    private bool worldActive;

    /// <summary>
    /// Marks the current world ready for personal task collections after WorldLoadedEvent.
    /// </summary>
    public void Activate()
    {
        Deactivate();
        worldActive = true;
    }

    /// <summary>
    /// Loads the task collection for one verified owner without exposing any other owner's data.
    /// </summary>
    public TaskStorageLoadResult Open(ServerTaskOwner owner)
    {
        if (!worldActive)
        {
            return TaskStorageLoadResult.Unavailable(
                "Personal server tasks are unavailable until the current world has finished loading.");
        }

        if (collections.TryGetValue(owner, out var existingCollection))
        {
            return existingCollection.LoadResult;
        }

        var manager = new TaskManager();
        var categories = new TaskCategoryCatalog();
        var coordinator = new TaskPersistenceCoordinator(manager, categories, new PersonalServerTaskStorage(owner));
        var loadResult = coordinator.Load();

        if (!loadResult.CanRestore)
        {
            coordinator.Dispose();
            return loadResult;
        }

        collections.Add(owner, new PersonalTaskCollection(manager, categories, coordinator, loadResult));
        return loadResult;
    }

    /// <summary>
    /// Applies a mutation only to the personal collection identified by the verified owner.
    /// </summary>
    public bool TryApply(ServerTaskOwner owner, Action<TaskManager, TaskCategoryCatalog> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (!collections.TryGetValue(owner, out var collection))
        {
            return false;
        }

        try
        {
            operation(collection.TaskManager, collection.CategoryCatalog);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Stops all personal collection coordinators when the hosted or dedicated world stops.
    /// </summary>
    public void Deactivate()
    {
        foreach (var collection in collections.Values)
        {
            collection.Persistence.Dispose();
        }

        collections.Clear();
        worldActive = false;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Deactivate();
    }

    private sealed record PersonalTaskCollection(
        TaskManager TaskManager,
        TaskCategoryCatalog CategoryCatalog,
        TaskPersistenceCoordinator Persistence,
        TaskStorageLoadResult LoadResult);
}
