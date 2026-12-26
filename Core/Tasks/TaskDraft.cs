namespace EmberTasks.Core.Tasks;

/// <summary>
/// Collects the editable fields used when a task is created or changed.
/// </summary>
internal sealed record TaskDraft(
    string Title,
    string? Description,
    TaskCategoryId Category,
    TaskPriority Priority)
{
    /// <summary>The priority of a new task when the player has not chosen one, the same in every user interface.</summary>
    public const TaskPriority DefaultPriority = TaskPriority.Normal;
}
