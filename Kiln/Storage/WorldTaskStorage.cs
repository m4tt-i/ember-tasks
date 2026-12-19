using EmberTasks.Core.Storage;
using EmberTasks.Core.Tasks;
using Kiln;

namespace EmberTasks.Kiln.Storage;

/// <summary>
/// Stores one task collection as data owned by the current Kiln world.
/// </summary>
/// <remarks>
/// Kiln persists this document in its world sidecar. The adapter never falls back to local storage when world data is
/// unavailable, which prevents accidental mixing of local and world-owned tasks.
/// </remarks>
internal sealed class WorldTaskStorage : ITaskStorage
{
    private const string StorageKey = "ember-tasks.tasks";

    /// <inheritdoc />
    public TaskStorageLoadResult Load()
    {
        if (!Capabilities.Is("kiln.saves") || !Saves.Available || !Saves.WorldDataReady)
        {
            return TaskStorageLoadResult.Unavailable(
                "World task storage is unavailable until Kiln has loaded the current world's persistent data.");
        }

        if (!WorldData.Contains(StorageKey))
        {
            return TaskStorageLoadResult.Missing();
        }

        try
        {
            var document = WorldData.Get<TaskStorageDocument>(StorageKey);
            return TaskStorageLoadResult.Loaded(document.RestoreTasks());
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentException)
        {
            return TaskStorageLoadResult.Invalid(
                "The world task storage document could not be read safely and was left unchanged.");
        }
    }

    /// <inheritdoc />
    public void Save(IReadOnlyCollection<EmberTask> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        if (!Capabilities.Is("kiln.saves") || !Saves.Available || !Saves.WorldDataReady)
        {
            throw new InvalidOperationException(
                "World task storage is unavailable until Kiln has loaded the current world's persistent data.");
        }

        WorldData.Set(StorageKey, TaskStorageDocument.Create(tasks));
    }
}
