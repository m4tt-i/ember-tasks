namespace EmberTasks.Core.Tasks;

/// <summary>
/// Describes the lifecycle state of a task.
/// </summary>
internal enum EmberTaskStatus
{
    Open,
    InProgress,
    Completed,
    Cancelled,
    Archived
}
