namespace EmberTasks.Core.Tasks;

/// <summary>
/// Collects the editable fields used when a task is created or changed.
/// </summary>
internal sealed record TaskDraft(
    string Title,
    string? Description,
    TaskCategoryId Category,
    TaskPriority Priority);
