using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Loads and saves one isolated collection of Ember Tasks data.
/// </summary>
/// <remarks>
/// Implementations represent one storage scope only. They must never copy data to another scope implicitly.
/// </remarks>
internal interface ITaskStorage
{
    /// <summary>
    /// Loads the current storage document without modifying it.
    /// </summary>
    TaskStorageLoadResult Load();

    /// <summary>
    /// Replaces the current storage document with a validated snapshot.
    /// </summary>
    void Save(IReadOnlyCollection<EmberTask> tasks);
}
