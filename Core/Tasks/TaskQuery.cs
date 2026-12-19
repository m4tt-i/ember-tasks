namespace EmberTasks.Core.Tasks;

/// <summary>
/// Describes optional search, filter, and sort criteria for a task collection.
/// </summary>
internal sealed record TaskQuery(
    string? SearchText = null,
    TaskCategoryId? Category = null,
    TaskPriority? Priority = null,
    EmberTaskStatus? Status = null,
    TaskSortField SortField = TaskSortField.CreatedAt,
    TaskSortDirection SortDirection = TaskSortDirection.Descending);
