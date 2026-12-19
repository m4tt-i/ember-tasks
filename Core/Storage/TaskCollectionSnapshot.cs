using EmberTasks.Core.Tasks;

namespace EmberTasks.Core.Storage;

/// <summary>
/// Contains all data that must be persisted atomically for one isolated task scope.
/// </summary>
internal sealed record TaskCollectionSnapshot(
    IReadOnlyList<EmberTask> Tasks,
    IReadOnlyList<TaskCategoryDefinition> CustomCategories)
{
    /// <summary>
    /// Gets an empty collection with no custom categories.
    /// </summary>
    public static TaskCollectionSnapshot Empty { get; } = new([], []);
}
