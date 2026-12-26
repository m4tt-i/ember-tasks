namespace EmberTasks.Core.Tasks;

/// <summary>Contains what the HUD shows of one pinned task.</summary>
internal sealed record PinnedTask(Guid Id, string Title, TaskPriority Priority, bool IsOpen, bool CanComplete = true)
{
    /// <summary>
    /// Selects the open pinned tasks, highest priority first and otherwise in the order they were pinned.
    /// </summary>
    /// <remarks>
    /// Pins of tasks that are not in <paramref name="tasks"/> are ignored. They may belong to another server or world.
    /// </remarks>
    /// <param name="tasks">The tasks that are currently available.</param>
    /// <param name="pinnedIds">The pinned identifiers, oldest pin first.</param>
    /// <param name="keptIds">Pinned tasks to keep in place even when they are completed.</param>
    public static IReadOnlyList<PinnedTask> Select(
        IEnumerable<PinnedTask> tasks,
        IReadOnlyList<Guid> pinnedIds,
        IReadOnlySet<Guid>? keptIds = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(pinnedIds);

        if (pinnedIds.Count == 0)
        {
            return [];
        }

        var positions = new Dictionary<Guid, int>();

        for (var index = 0; index < pinnedIds.Count; index++)
        {
            positions[pinnedIds[index]] = index;
        }

        return
        [
            .. tasks
                .Where(task => (task.IsOpen || keptIds?.Contains(task.Id) == true) && positions.ContainsKey(task.Id))
                .OrderByDescending(task => task.Priority)
                .ThenBy(task => positions[task.Id])
        ];
    }
}
