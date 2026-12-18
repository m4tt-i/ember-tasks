namespace EmberTasks.Core.Tasks;

/// <summary>
/// Identifies the operation that changed an in-memory task collection.
/// </summary>
internal enum TaskChangeKind
{
    Created,
    Edited,
    Completed,
    Reopened,
    Deleted
}
