using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Describes the outcome of loading a task-storage scope.
/// </summary>
internal sealed record TaskStorageLoadResult(
    TaskStorageLoadStatus Status,
    IReadOnlyList<EmberTask> Tasks,
    string? Message = null)
{
    /// <summary>
    /// Gets whether the result can safely replace an in-memory task collection.
    /// </summary>
    public bool CanRestore => Status is TaskStorageLoadStatus.Missing or TaskStorageLoadStatus.Loaded;

    /// <summary>
    /// Creates a result for storage that has not yet been created.
    /// </summary>
    public static TaskStorageLoadResult Missing()
    {
        return new TaskStorageLoadResult(TaskStorageLoadStatus.Missing, []);
    }

    /// <summary>
    /// Creates a result containing a validated stored snapshot.
    /// </summary>
    public static TaskStorageLoadResult Loaded(IReadOnlyList<EmberTask> tasks)
    {
        return new TaskStorageLoadResult(TaskStorageLoadStatus.Loaded, tasks);
    }

    /// <summary>
    /// Creates a result that preserves data because it could not be read safely.
    /// </summary>
    public static TaskStorageLoadResult Invalid(string message)
    {
        return new TaskStorageLoadResult(TaskStorageLoadStatus.Invalid, [], message);
    }

    /// <summary>
    /// Creates a result for a storage scope that is not available in the current runtime.
    /// </summary>
    public static TaskStorageLoadResult Unavailable(string message)
    {
        return new TaskStorageLoadResult(TaskStorageLoadStatus.Unavailable, [], message);
    }
}
