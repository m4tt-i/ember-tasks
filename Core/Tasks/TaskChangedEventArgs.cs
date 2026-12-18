namespace EmberTasks.Core.Tasks;

/// <summary>
/// Provides the task and operation details of an in-memory task collection change.
/// </summary>
internal sealed class TaskChangedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a change event.
    /// </summary>
    public TaskChangedEventArgs(TaskChangeKind kind, EmberTask task)
    {
        Kind = kind;
        Task = task;
    }

    /// <summary>
    /// Gets the operation that changed the collection.
    /// </summary>
    public TaskChangeKind Kind { get; }

    /// <summary>
    /// Gets the affected task.
    /// </summary>
    public EmberTask Task { get; }
}
